# Deep Desktop AI

Two builds are provided. Choose the one matching how you want to use the assistant.

## Recommended for an assistant embedded in a browser webpage

Use the **Chrome / Edge BrowserExtension** folder.

- The assistant panel is rendered inside the current webpage (Shadow DOM).
- Press F9 while Chrome/Edge is focused to show or hide it.
- It does not create a Windows app window, tray process, or taskbar entry.
- It works only inside supported browser webpages. It does not integrate into Word, Visual Studio, games, or arbitrary Windows applications.
- It does not inspect page content or capture the screen.

Install instructions: [BrowserExtension/README.md](BrowserExtension/README.md).

Download the extension ZIP from the latest successful GitHub Actions run under the artifact named **DeepDesktopAI-browser-extension**, or download this repository and load the BrowserExtension folder unpacked from chrome://extensions or edge://extensions.

## Optional Windows desktop build

The original WPF application remains in the root project:

- DeepDesktopAI.csproj / DeepDesktopAI.sln
- It runs as a Windows process and has a System Tray icon.
- F9 opens a separate borderless overlay window over the active desktop application.
- This is not the fully embedded browser experience. Do not use this edition if you do not want a separate Windows process/tray icon.

Build with .NET 10 SDK:

    dotnet restore
    dotnet build -c Release
    dotnet run

A self-contained Windows x64 ZIP is also published as **DeepDesktopAI-win-x64** in GitHub Actions.

## AI provider configuration

Both editions use an OpenAI-compatible Chat Completions endpoint. API calls are made only when the user presses Send. API billing is separate from a ChatGPT subscription. Never commit API keys.

## Privacy and permissions

The browser extension asks for access to HTTP/HTTPS webpages so it can show its panel across sites, and endpoint access for AI requests. Its code does not read webpage text, inspect form fields, record audio, capture screenshots, inject code into the host page's JavaScript world, or modify the host page outside its Shadow DOM container.

## CI

GitHub Actions builds the optional Windows desktop app and packages both downloadable ZIP artifacts on pushes to main.
