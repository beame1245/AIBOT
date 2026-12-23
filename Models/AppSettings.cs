namespace DeepDesktopAI.Models;

public sealed class AppSettings
{
    public string ApiBaseUrl { get; set; } = "https://api.openai.com/v1";
    public string Model { get; set; } = "gpt-4o-mini";
    public string HotkeyKey { get; set; } = "F9";
    public bool HotkeyCtrl { get; set; }
    public bool HotkeyAlt { get; set; }
    public bool HotkeyShift { get; set; }
    public bool HotkeyWin { get; set; }
    public bool AlwaysOnTop { get; set; }
    public bool StartWithWindows { get; set; }
    public int ContextMessageLimit { get; set; } = 24;
    public int ContextCharacterLimit { get; set; } = 24000;

    public AppSettings Copy() => new()
    {
        ApiBaseUrl = ApiBaseUrl,
        Model = Model,
        HotkeyKey = HotkeyKey,
        HotkeyCtrl = HotkeyCtrl,
        HotkeyAlt = HotkeyAlt,
        HotkeyShift = HotkeyShift,
        HotkeyWin = HotkeyWin,
        AlwaysOnTop = AlwaysOnTop,
        StartWithWindows = StartWithWindows,
        ContextMessageLimit = ContextMessageLimit,
        ContextCharacterLimit = ContextCharacterLimit
    };
}
