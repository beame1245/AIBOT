# Deep Desktop AI — Chrome / Edge overlay

The extension places its chat panel inside supported webpages using Shadow DOM. It has two AI modes:

- Local AI (Ollama): the recommended mode for local, no-per-message-API-billing use. The model runs on this PC. No API key is needed. Follow LOCAL-AI.md.
- Custom API: optional OpenAI-compatible endpoint. The provider may charge for API usage.

## Install

1. Download the latest DeepDesktopAI-browser-extension artifact from GitHub Actions, or download the repository ZIP.
2. Extract the ZIP.
3. Open chrome://extensions (Chrome) or edge://extensions (Edge).
4. Enable Developer mode.
5. Click Load unpacked and select the BrowserExtension folder (the folder containing manifest.json).

## Use

1. Open a normal HTTP/HTTPS webpage.
2. Press F9 to show or hide the panel inside that page.
3. Open Settings and select Local AI or Custom API.
4. In Local AI mode, install Ollama, download a model, allow the extension origin, then use Check local AI. No API key is required.
5. Send with the button or Ctrl+Enter. Esc cancels a request.

The extension does not create a Windows app window, tray icon, or taskbar process. It does not work inside browser-internal pages, PDF viewer pages, or arbitrary desktop apps.

## Permissions and privacy

The extension runs its UI in supported pages, but it does not read page text, inspect form fields, capture screenshots, or record audio. AI requests are made by the extension service worker, not by the webpage.

Local mode contacts the Ollama service at 127.0.0.1:11434. The model must be downloaded once. Chat history and settings are stored in this browser profile. For local-model setup, see LOCAL-AI.md.

Configure OLLAMA_ORIGINS for this extension's exact ID. Do not use a wildcard unless you understand the broader permission.
