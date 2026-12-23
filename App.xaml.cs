using System.Threading;
using System.Windows;
using DeepDesktopAI.Core;
using DeepDesktopAI.Data;
using DeepDesktopAI.ViewModels;
using DeepDesktopAI.Views;

namespace DeepDesktopAI;

public partial class App : System.Windows.Application
{
    private Mutex? _instanceMutex;
    private bool _ownsMutex;
    private TrayService? _tray;
    private HotkeyService? _hotkey;
    private SettingsService? _settingsService;
    private CredentialStore? _credentials;
    private MainWindow? _mainWindow;
    private MainViewModel? _mainViewModel;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _instanceMutex = new Mutex(true, "DeepDesktopAI.SingleInstance.1", out bool createdNew);
        _ownsMutex = createdNew;
        if (!createdNew)
        {
            Shutdown();
            return;
        }

        try
        {
            _settingsService = new SettingsService();
            var settings = await _settingsService.LoadAsync();
            _credentials = new CredentialStore();
            var database = new ChatDatabase();
            await database.InitializeAsync();
            var aiService = new AIService(_credentials);
            var chatViewModel = new ChatViewModel(database, aiService, _credentials, settings);
            _mainViewModel = new MainViewModel(chatViewModel, settings);
            _hotkey = new HotkeyService();
            _mainWindow = new MainWindow(_mainViewModel, _hotkey);
            _mainWindow.SettingsRequested += OpenSettings;
            _mainWindow.ExitRequested += ExitApplication;
            _mainWindow.EnsureNativeHandle();

            _tray = new TrayService(
                showWindow: ShowAssistant,
                hideWindow: HideAssistant,
                openSettings: OpenSettings,
                exit: ExitApplication);

            _mainViewModel.SetStatus("Ready · Press F9 to open");
            RegisterHotkey();
            await chatViewModel.InitializeAsync();
        }
        catch (Exception ex)
        {
            _mainWindow?.AllowClose();
            System.Windows.MessageBox.Show($"Deep Desktop AI could not start.\n\n{ex.Message}", "Startup error",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
            Shutdown();
        }
    }

    private void RegisterHotkey()
    {
        if (_mainWindow is null || _hotkey is null || _mainViewModel is null) return;
        bool registered = _hotkey.Register(_mainWindow, _mainViewModel.Settings, ToggleAssistant);
        if (!registered)
            _tray?.ShowBalloon("Global shortcut unavailable", "The selected shortcut is already in use. Change it in Settings.");
    }

    private void OpenSettings()
    {
        if (_mainViewModel is null || _settingsService is null || _credentials is null) return;
        try
        {
            var dialog = new SettingsWindow(_mainViewModel.Settings, _credentials.ReadApiKey());
            if (_mainWindow?.IsVisible == true) dialog.Owner = _mainWindow;
            if (dialog.ShowDialog() != true) return;
            var updated = dialog.UpdatedSettings;
            _settingsService.SaveAsync(updated).GetAwaiter().GetResult();
            _credentials.SaveApiKey(dialog.ApiKey);
            StartupManager.SetEnabled(updated.StartWithWindows, StartupManager.GetLaunchCommand());
            _mainViewModel.UpdateSettings(updated);
            if (_mainWindow is not null) _mainWindow.Topmost = updated.AlwaysOnTop;
            RegisterHotkey();
            _tray?.ShowBalloon("Settings saved", "Your assistant settings have been updated.");
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"Settings could not be saved.\n\n{ex.Message}", "Settings error",
                System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
    }

    private void ShowAssistant()
    {
        if (_mainWindow is null) return;
        _mainWindow.Show();
        _mainWindow.WindowState = WindowState.Normal;
        _mainWindow.Activate();
    }

    private void HideAssistant() => _mainWindow?.Hide();

    private void ToggleAssistant()
    {
        if (_mainWindow is null) return;
        if (_mainWindow.IsVisible) HideAssistant();
        else ShowAssistant();
    }

    private void ExitApplication()
    {
        _hotkey?.Dispose();
        _tray?.Dispose();
        _mainWindow?.AllowClose();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotkey?.Dispose();
        _tray?.Dispose();
        if (_ownsMutex) _instanceMutex?.ReleaseMutex();
        _instanceMutex?.Dispose();
        base.OnExit(e);
    }
}
