# Deep Desktop AI

A transparent, privacy-conscious floating AI assistant for Windows 10/11. The app lives in the System Tray, opens/closes with a configurable global hotkey (F9 by default), streams OpenAI-compatible Chat Completions responses, and stores chat history in a local SQLite database.

## Features

- Single-instance WPF desktop app; closing the window hides it to the tray.
- Global hotkey through \`RegisterHotKey\` / \`UnregisterHotKey\`; reports conflicts and supports custom key/modifiers.
- System Tray menu: open, hide, Settings, Exit.
- OpenAI-compatible \`/chat/completions\` API with SSE streaming and cancellation.
- API key stored in the current Windows user's Credential Manager, never in source or settings JSON.
- Conversation history stored locally in SQLite under \`%LOCALAPPDATA%\\DeepDesktopAI\\chats.db\`.
- Settings stored under \`%APPDATA%\\DeepDesktopAI\\settings.json\`.
- Markdown basics, headings, lists, inline emphasis, and fenced code blocks.
- Optional always-on-top and per-user Windows startup registration.
- No automatic audio recording, screenshots, window inspection, process hiding, or requests before the user presses Send.

## Requirements

- Windows 10/11 x64. .NET 10 Desktop Runtime is not required for the self-contained publish package; SDK is required to build from source.
- .NET 10 SDK for development.
- Internet access and an API key for an OpenAI-compatible service to use AI chat. API usage may be billed separately by the provider; a ChatGPT subscription does not itself provide API credits.

> Note: .NET 10 on Windows 10 is supported only on supported Windows 10 servicing editions (such as LTSC/Enterprise). Windows 11 is recommended for new installations.

## Build from source

Install the **.NET 10 SDK** from https://dotnet.microsoft.com/download/dotnet/10.0 . Then, from the project directory:

\`\`\`powershell
dotnet --info
dotnet restore
dotnet build -c Release
dotnet run
\`\`\`

## Publish a standalone Windows app

Run:

\`\`\`powershell
./scripts/publish-win-x64.ps1
\`\`\`

The output will be in \`artifacts/publish/DeepDesktopAI.exe\`. It is self-contained and single-file; first launch may take slightly longer while native SQLite components are extracted by the runtime. If Inno Setup is installed and \`ISCC.exe\` is on \`PATH\`, the script also creates \`artifacts/installer/DeepDesktopAI-Setup-win-x64.exe\`.

## First run

1. Launch \`DeepDesktopAI.exe\` (or \`dotnet run\` while developing). The app starts in the System Tray.
2. Press **F9** to show the assistant. Press F9 again to hide it.
3. Open **Settings** from the left sidebar or tray menu.
4. Set your API base URL, model, and API key. For OpenAI, the base URL is \`https://api.openai.com/v1\`; use a model enabled for your account.
5. Save, then send a message. Responses stream into the conversation.
6. Use New chat to create another conversation. Press Ctrl+Enter to send a message and Esc to cancel a running request. Chat history remains on this Windows user profile.

## Settings and local data

- API key: Windows Credential Manager target \`DeepDesktopAI/AIProvider/APIKey\`.
- Settings: \`%APPDATA%\\DeepDesktopAI\\settings.json\`.
- Database: \`%LOCALAPPDATA%\\DeepDesktopAI\\chats.db\`.
- Startup toggle: current-user \`HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Run\` value \`DeepDesktopAI\`. No administrator rights are requested.

## Windows installer (optional)

Install Inno Setup 6 (https://jrsoftware.org/isinfo.php), ensure \`ISCC.exe\` is on \`PATH\`, then run \`./scripts/publish-win-x64.ps1\`. This also creates \`artifacts/installer/DeepDesktopAI-Setup-win-x64.exe\`. The installer is per-user (\`PrivilegesRequired=lowest\`) and does not request administrator privileges.

## GitHub Actions

The workflow in \`.github/workflows/windows-build.yml\` restores and builds the project on \`windows-latest\` using .NET 10 for pushes and pull requests. On pushes it also publishes a self-contained build and uploads \`DeepDesktopAI-win-x64.zip\` as a workflow artifact (available for 30 days).

## Architecture

\`\`\`text
App.xaml(.cs)
  ├─ SettingsService / CredentialStore
  ├─ HotkeyService (RegisterHotKey)
  ├─ TrayService (NotifyIcon)
  ├─ ChatDatabase (Microsoft.Data.Sqlite)
  ├─ AIService (HttpClient + SSE)
  └─ MainWindow / SettingsWindow
        └─ MainViewModel / ChatViewModel
\`\`\`

## Limitations

- The provider must implement the OpenAI Chat Completions-compatible streaming response format: \`data: {json}\` events ending with \`data: [DONE]\`.
- Markdown rendering intentionally covers common chat formatting; it is not a full browser-based Markdown engine.
- The app has not been digitally signed. Windows SmartScreen may show a warning for an unsigned build.
- Global hotkeys can conflict with other applications. Change the binding in Settings when that happens.

## Security

Never commit API keys. The API key is written to Windows Credential Manager through the native Credential Manager API. Conversation content is stored locally in SQLite; it is transmitted to the AI provider only when you send a request. Review your provider's data policy before use.

## License

MIT. See [LICENSE](LICENSE).
