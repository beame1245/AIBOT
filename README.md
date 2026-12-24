# Deep Desktop AI

Use the browser edition if you want the assistant panel to blend into the webpage you are using.

## Recommended: Browser overlay + Local AI

The Chrome / Edge extension draws a chat panel inside supported webpages using Shadow DOM. Press F9 to show or hide it. It does not create a Windows desktop window, System Tray icon, or separate taskbar app.

The extension can use local AI through Ollama:

- No API key is required.
- No per-message cloud API billing.
- The model runs on your PC; model downloads use disk space and inference uses RAM/GPU.
- The assistant sends prompts to the local Ollama server, not to the website you are viewing.

Start here: BrowserExtension/LOCAL-AI.md.

## Install the browser extension

1. Download the latest DeepDesktopAI-browser-extension artifact from the Actions tab or download the repository ZIP.
2. Extract it.
3. Open chrome://extensions (Chrome) or edge://extensions (Edge).
4. Turn on Developer mode.
5. Choose Load unpacked and select the BrowserExtension folder.

Then open a supported webpage and press F9.

## Optional cloud API mode

The extension still offers Custom OpenAI-compatible API mode in Settings. You must provide that provider's API key and API billing may apply. Local AI mode is the default.

## Optional Windows desktop build

The original WPF desktop project remains in the root:

- DeepDesktopAI.csproj and DeepDesktopAI.sln
- It runs as a Windows process and has a System Tray icon.
- F9 opens a separate borderless overlay window over the active desktop app.

Do not use this edition if you do not want a separate Windows process.

## CI

GitHub Actions validates the extension scripts, builds the WPF application, and uploads two ZIP artifacts:

- DeepDesktopAI-browser-extension
- DeepDesktopAI-win-x64
