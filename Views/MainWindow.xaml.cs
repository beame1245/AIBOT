using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Input;
using DeepDesktopAI.Core;
using DeepDesktopAI.ViewModels;
using Forms = System.Windows.Forms;

namespace DeepDesktopAI.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;
    private readonly HotkeyService _hotkey;
    private bool _allowClose;
    private IntPtr _previousForegroundWindow;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", SetLastError = true)] private static extern bool GetWindowRect(IntPtr hWnd, out NativeRect rect);
    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);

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

    public void ShowOverlay()
    {
        IntPtr ownHandle = new WindowInteropHelper(this).Handle;
        IntPtr foreground = GetForegroundWindow();
        if (foreground != IntPtr.Zero && foreground != ownHandle)
            _previousForegroundWindow = foreground;

        PositionOverForeground(foreground);
        if (!IsVisible) Show();
        WindowState = WindowState.Normal;
        Topmost = _viewModel.Settings.AlwaysOnTop;
        Activate();
        Dispatcher.BeginInvoke(() => { MessageInput.Focus(); Keyboard.Focus(MessageInput); });
    }

    public void HideOverlay()
    {
        if (IsVisible) Hide();
        if (_previousForegroundWindow != IntPtr.Zero && IsWindow(_previousForegroundWindow))
            SetForegroundWindow(_previousForegroundWindow);
    }

    private void PositionOverForeground(IntPtr foreground)
    {
        Forms.Screen screen = foreground != IntPtr.Zero
            ? Forms.Screen.FromHandle(foreground)
            : Forms.Screen.PrimaryScreen ?? Forms.Screen.AllScreens[0];
        var area = screen.WorkingArea;

        Width = Math.Min(640, Math.Max(480, area.Width - 24));
        Height = Math.Min(700, Math.Max(460, area.Height - 24));

        NativeRect target = default;
        bool hasTarget = foreground != IntPtr.Zero && GetWindowRect(foreground, out target);
        double proposedLeft = hasTarget ? target.Right - Width - 18 : area.Right - Width - 24;
        double proposedTop = hasTarget ? target.Top + 64 : area.Top + 60;

        double minLeft = area.Left + 12;
        double maxLeft = Math.Max(minLeft, area.Right - Width - 12);
        double minTop = area.Top + 12;
        double maxTop = Math.Max(minTop, area.Bottom - Height - 12);
        Left = Math.Clamp(proposedLeft, minLeft, maxLeft);
        Top = Math.Clamp(proposedTop, minTop, maxTop);
    }

    private async Task ScrollToLatestAsync()
    {
        await Dispatcher.InvokeAsync(() => MessageScroller.ScrollToEnd());
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_allowClose)
        {
            e.Cancel = true;
            HideOverlay();
        }
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.Left && e.ButtonState == MouseButtonState.Pressed)
            DragMove();
    }

    private void Hide_Click(object sender, RoutedEventArgs e) => HideOverlay();
    private void Settings_Click(object sender, RoutedEventArgs e) => SettingsRequested?.Invoke();
    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show("Clear all messages in this conversation?", "Clear conversation", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            _viewModel.Chat.ClearConversationCommand.Execute(null);
    }
}
