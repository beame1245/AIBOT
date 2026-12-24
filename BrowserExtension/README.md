# Deep Desktop AI — Chrome / Edge Overlay

This version is a browser extension. It displays the chat panel inside the current webpage using a content script and Shadow DOM. It does not launch a Windows desktop process, window, taskbar entry, or System Tray icon.

## Scope

- F9 toggles the panel while a normal Chrome/Edge webpage is focused. It is not a system-wide shortcut outside the browser.
- The panel is an extension-owned UI layer within the webpage viewport, not a built-in feature of the website.
- The extension does not read page text, inspect inputs, capture screenshots, record audio, or change the website DOM outside its own Shadow DOM.
- Browser-internal pages (chrome://, edge://), extension store pages, PDF viewer pages, and some protected pages cannot host content scripts.
- To display on webpages, Chrome/Edge asks for permission to run on HTTP/HTTPS sites. Review that permission before installing.

## Install

### Google Chrome
1. Download the repository ZIP and extract it.
2. Open chrome://extensions.
3. Enable Developer mode.
4. Click Load unpacked.
5. Select the BrowserExtension folder.

### Microsoft Edge
1. Open edge://extensions.
2. Enable Developer mode.
3. Click Load unpacked.
4. Select the BrowserExtension folder.

## Use

1. Open a normal webpage.
2. Press F9 to show the panel inside the page.
3. Press F9 again or click × to hide it.
4. Open Settings and enter the API base URL, model, and API key.
5. Press Send or Ctrl+Enter to send. Esc cancels a request.
6. Use the browser extensions page to disable or remove the extension. It does not run as a Windows tray application.

The toolbar button can also toggle the panel. You can unpin the toolbar icon from the browser's extensions menu; F9 still works in supported webpages.

## Data and privacy

- Settings and API key are stored in chrome.storage.local in this browser profile.
- Chat history is stored in extension-origin IndexedDB.
- Requests go directly from the browser to the configured provider. There is no Deep Desktop AI server relaying them.
- Browser extension storage is not equivalent to Windows Credential Manager. Use only a trusted browser profile; remove the API key in Settings before sharing the profile or device.
