using DeepDesktopAI.Core;
using DeepDesktopAI.Models;

namespace DeepDesktopAI.ViewModels;

public sealed class MainViewModel(ChatViewModel chat, AppSettings settings) : ObservableObject
{
    private string _status = "Starting…";
    private bool _isAlwaysOnTop = settings.AlwaysOnTop;
    public ChatViewModel Chat { get; } = chat;
    public AppSettings Settings { get; private set; } = settings;
    public string Status { get => _status; private set => SetProperty(ref _status, value); }
    public bool IsAlwaysOnTop { get => _isAlwaysOnTop; set { if (SetProperty(ref _isAlwaysOnTop, value)) Settings.AlwaysOnTop = value; } }
    public event Action? SettingsRequested;

    public void SetStatus(string status) => Status = status;
    public void RequestSettings() => SettingsRequested?.Invoke();
    public void UpdateSettings(AppSettings updated)
    {
        Settings = updated;
        IsAlwaysOnTop = updated.AlwaysOnTop;
        Chat.UpdateSettings(updated);
        OnPropertyChanged(nameof(Settings));
    }
}
