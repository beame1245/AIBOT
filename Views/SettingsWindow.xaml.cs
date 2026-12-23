using System.Windows;
using DeepDesktopAI.Models;

namespace DeepDesktopAI.Views;

public partial class SettingsWindow : Window
{
    public AppSettings UpdatedSettings { get; private set; }
    public string ApiKey => ApiKeyBox.Password.Trim();

    public SettingsWindow(AppSettings settings, string currentApiKey)
    {
        InitializeComponent();
        UpdatedSettings = settings.Copy();
        ApiBaseUrlBox.Text = settings.ApiBaseUrl;
        ModelBox.Text = settings.Model;
        ApiKeyBox.Password = currentApiKey;
        HotkeyBox.Text = settings.HotkeyKey;
        CtrlCheck.IsChecked = settings.HotkeyCtrl;
        AltCheck.IsChecked = settings.HotkeyAlt;
        ShiftCheck.IsChecked = settings.HotkeyShift;
        WinCheck.IsChecked = settings.HotkeyWin;
        AlwaysOnTopCheck.IsChecked = settings.AlwaysOnTop;
        StartupCheck.IsChecked = settings.StartWithWindows;
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!Uri.TryCreate(ApiBaseUrlBox.Text.Trim(), UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        { MessageBox.Show("Enter a valid HTTP or HTTPS API base URL.", "Invalid URL", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        if (string.IsNullOrWhiteSpace(ModelBox.Text) || string.IsNullOrWhiteSpace(HotkeyBox.Text))
        { MessageBox.Show("Model and shortcut key are required.", "Missing setting", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
        UpdatedSettings = new AppSettings
        {
            ApiBaseUrl = ApiBaseUrlBox.Text.Trim().TrimEnd('/'), Model = ModelBox.Text.Trim(), HotkeyKey = HotkeyBox.Text.Trim(),
            HotkeyCtrl = CtrlCheck.IsChecked == true, HotkeyAlt = AltCheck.IsChecked == true,
            HotkeyShift = ShiftCheck.IsChecked == true, HotkeyWin = WinCheck.IsChecked == true,
            AlwaysOnTop = AlwaysOnTopCheck.IsChecked == true, StartWithWindows = StartupCheck.IsChecked == true
        };
        DialogResult = true;
    }
    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
