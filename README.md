# Deep Desktop AI

A transparent Windows desktop AI assistant. The app stays in the System Tray, opens and hides with a configurable global shortcut (F9 by default), streams responses from an OpenAI-compatible API, and stores chat history in SQLite on this PC.

## Features

- WPF desktop app with a single-instance guard.
- Closing the window hides it to the System Tray; use the tray menu to open, hide, configure, or exit.
- Global hotkey via Windows RegisterHotKey API, with conflict detection and configurable key/modifiers.
- Streaming Chat Completions-compatible API requests and cancellation.
- API key stored in the signed-in Windows user's Credential Manager, not in source code or settings JSON.
- Conversation history stored locally in SQLite.
- Settings for API endpoint, model, shortcut, always-on-top, and launch-at-sign-in.
- Markdown headings, lists, emphasis, and fenced code blocks.
- No automatic audio recording, screenshots, inspection of other application windows, process hiding, or requests before the user presses Send.

## Requirements

- Windows 11 x64 recommended. Windows 10 support depends on the Windows servicing edition supported by .NET 10.
- .NET 10 SDK to build from source.
- Internet connection and an API key for an OpenAI-compatible provider to use chat. API usage may be billed separately; a ChatGPT subscription does not include API credits.

## Build from source

Install the .NET 10 SDK from https://dotnet.microsoft.com/download/dotnet/10.0.

Open PowerShell in the repository folder and run:

    dotnet --info
    dotnet restore
    dotnet build -c Release
    dotnet run

## Publish a standalone Windows app

Run this PowerShell script from the repository folder:

    .\scripts\publish-win-x64.ps1

The self-contained executable is written to artifacts/publish/DeepDesktopAI.exe. It does not require the .NET Desktop Runtime to be installed on the target PC.

To create an optional installer, install Inno Setup 6 and ensure ISCC.exe is on PATH before running the publish script. The installer is per-user and does not request administrator privileges.

## First launch

1. Start DeepDesktopAI.exe. The app adds an icon to the System Tray.
2. Press F9 to open the assistant. Press F9 again to hide it.
3. Open Settings from the assistant or tray menu.
4. Enter an API base URL, model name, and API key. For OpenAI, use https://api.openai.com/v1 and a model enabled for your account.
5. Save the settings and send a message. Responses stream into the chat.
6. Use New chat to create conversations. Ctrl+Enter sends; Esc cancels the current request.

## Local settings and data

- API key: Windows Credential Manager entry named DeepDesktopAI/AIProvider/APIKey.
- Settings: %APPDATA%/DeepDesktopAI/settings.json.
- Database: %LOCALAPPDATA%/DeepDesktopAI/chats.db.
- Startup entry: current-user Run key under HKCU. No administrator rights are requested.

Conversation text remains local unless you press Send. When you send a message, the selected context is transmitted to the configured provider.

## GitHub Actions

The workflow at .github/workflows/windows-build.yml restores and builds the project on windows-latest with .NET 10. On pushes to main it also publishes a self-contained Windows x64 ZIP and uploads it as a GitHub Actions artifact for 30 days.

## Architecture

- Core: AIService, HotkeyService, TrayService, CredentialStore, SettingsService, StartupManager.
- Models: app settings, messages, and conversations.
- ViewModels: MVVM commands and chat state.
- Views: floating assistant window, settings window, and Markdown renderer.
- Data: SQLite persistence.

## Limitations and security

- The provider must support the OpenAI Chat Completions streaming format.
- Markdown rendering is intentionally lightweight, not a full browser Markdown engine.
- The app is unsigned; Windows SmartScreen may warn when launching a self-built executable.
- A global shortcut can conflict with another application; change it in Settings.
- Never commit API keys. Review your provider's privacy and data-retention terms.

## License

MIT. See LICENSE.
