using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using DeepDesktopAI.Core;
using DeepDesktopAI.ViewModels;

namespace DeepDesktopAI.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly HotkeyService _hotkey;
    private bool _allowClose;
    public event Action? SettingsRequested;
    public event Action? ExitRequested;

    public MainWindow(MainViewModel viewModel, HotkeyService hotkey)
    {
        InitializeComponent();
        _viewModel = viewModel; _hotkey = hotkey; DataContext = viewModel;
        Topmost = viewModel.Settings.AlwaysOnTop;
        _viewModel.SettingsRequested += () => SettingsRequested?.Invoke();
        _hotkey.RegistrationFailed += (_, message) => Dispatcher.Invoke(() => _viewModel.SetStatus("Hotkey unavailable · " + message));
        Loaded += (_, _) => _ = ScrollToLatestAsync();
        _viewModel.Chat.Messages.CollectionChanged += (_, _) => _ = ScrollToLatestAsync();
    }

    public void EnsureNativeHandle() => new WindowInteropHelper(this).EnsureHandle();

    public void AllowClose() => _allowClose = true;

    private async Task ScrollToLatestAsync()
    {
        await Dispatcher.InvokeAsync(() => MessageScroller.ScrollToEnd());
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_allowClose) { e.Cancel = true; Hide(); }
    }
    private void Hide_Click(object sender, RoutedEventArgs e) => Hide();
    private void Settings_Click(object sender, RoutedEventArgs e) => SettingsRequested?.Invoke();
    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Clear all messages in this conversation?", "Clear conversation", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            _viewModel.Chat.ClearConversationCommand.Execute(null);
    }
}
