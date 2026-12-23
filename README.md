# Deep Desktop AI

A transparent Windows desktop AI overlay. The app runs in the background in the System Tray. Press F9 (configurable) to show a compact, borderless, taskbar-free chat panel over the currently active application; press F9 again to hide it and return focus to the previous app.

## Important technical note

The overlay is a separate, transparent Windows top-level window owned by this process. Windows does not provide a safe universal way to turn one program into an internal child control of every unrelated application. This implementation does not inject code, hook other apps' UI, read their content, capture their screens, or disguise its process. It only uses the foreground window's outer rectangle to place the overlay, and then focuses its own chat input when shown.

## Features

- Background-first, single-instance WPF app: no main window is shown at startup.
- F9 opens and hides a borderless floating overlay above the app you are using.
- Overlay has no title bar and no taskbar button; it can be dragged and resized.
- Hiding restores focus to the previously active window when Windows permits it.
- System Tray menu: open overlay, hide overlay, settings, and exit.
- Global hotkey via Windows RegisterHotKey API, conflict detection, configurable key/modifiers.
- OpenAI-compatible streaming Chat Completions API and cancellation.
- API key stored in the current Windows user's Credential Manager.
- Conversations stored locally in SQLite.
- Settings for endpoint, model, hotkey, always-on-top, and startup.
- Lightweight Markdown and code block display.
- No automatic audio, screenshots, reading other apps' text, process hiding, or hidden background network requests. AI is called only when Send is pressed.

## Requirements

- Windows 11 x64 recommended. Windows 10 support depends on supported Windows 10 servicing editions.
- .NET 10 SDK to build from source.
- An API key for an OpenAI-compatible provider to use cloud chat. API use may cost money separately.

## Build

Install .NET 10 SDK from https://dotnet.microsoft.com/download/dotnet/10.0, then run in PowerShell:

    dotnet restore
    dotnet build -c Release
    dotnet run

## Publish standalone Windows x64

    .\scripts\publish-win-x64.ps1

The self-contained executable will be in artifacts/publish/DeepDesktopAI.exe. It does not need a separate .NET Desktop Runtime installed on the target PC.

To build the optional per-user installer, install Inno Setup 6 and ensure ISCC.exe is on PATH before running the script.

## Use

1. Launch DeepDesktopAI.exe. It starts in the System Tray and does not open a normal app window.
2. Focus the application you are working in.
3. Press F9. The assistant panel appears near the upper-right part of that application window, without a title bar or taskbar entry.
4. Type into the assistant and press Ctrl+Enter or click Send. Esc cancels an active request.
5. Press F9 or click × to hide the overlay. Focus returns to the previous application when possible.
6. Open Settings from the tray icon or overlay to configure the API key, endpoint, model, shortcut, and startup option.
7. Choose Exit in the System Tray menu to stop the background process completely.

## Local data

- API key: Windows Credential Manager target DeepDesktopAI/AIProvider/APIKey.
- Settings: %APPDATA%\DeepDesktopAI\settings.json.
- Chat history: %LOCALAPPDATA%\DeepDesktopAI\chats.db.
- Startup entry: current-user Run key. No administrator rights are requested.

The assistant sends the selected chat context to your configured provider only after you press Send. Review that provider's privacy and billing policies.

## CI and release artifact

GitHub Actions builds the project on Windows with .NET 10 and publishes a self-contained x64 ZIP on pushes to main. See the Actions tab for the latest successful build artifact.

## License

MIT. See LICENSE.
