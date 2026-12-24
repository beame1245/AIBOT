# Local AI setup (Ollama)

The browser overlay remains embedded in the current webpage. Ollama is only the local inference engine. Prompts are sent to your own PC at 127.0.0.1; in Local AI mode the extension does not send prompts to a hosted AI service.

## 1. Install Ollama

Download the Windows installer from:

https://ollama.com/download/windows

Install it, then open PowerShell and check:

    ollama --version

Ollama's local server normally listens at http://127.0.0.1:11434.

## 2. Find the extension ID

1. Open chrome://extensions or edge://extensions.
2. Find Deep Desktop AI — Browser Overlay.
3. Copy its 32-character ID shown on the extension card or in Details.

## 3. Allow this extension to reach local Ollama

Ollama restricts browser-extension origins by default. In PowerShell, open the folder containing this file and run:

    .\setup-local-ai.ps1 -ExtensionId YOUR_32_CHARACTER_EXTENSION_ID

The script adds only this extension origin to the user's OLLAMA_ORIGINS setting and downloads the selected model. It does not create an API key. It does not expose Ollama on the LAN; Ollama remains on the local machine.

After the script finishes, exit Ollama from its notification-area icon and start Ollama again from the Windows Start menu so it reads the new setting.

The origin is restricted to this extension ID. Avoid using a wildcard origin unless you understand that it allows all browser extensions to contact your local Ollama server.

## 4. Download a model

The script defaults to qwen3.5:4b, listed at approximately 3.3–4.0 GB. You can choose a smaller model if your PC has limited memory:

    .\setup-local-ai.ps1 -ExtensionId YOUR_ID -Model qwen3.5:2b

The smaller 2B model requires less storage but is generally less capable. Model file size is not the same as total RAM needed while running. Performance depends on available system RAM, GPU/VRAM, and other programs running at the same time.

## 5. Configure the extension

1. Reload the extension at chrome://extensions or edge://extensions (click its reload icon).
2. Refresh the webpage where the overlay runs.
3. Press F9 and open Settings.
4. Select Local AI on this PC (Ollama — no API key).
5. Set Model name to the exact downloaded model tag, e.g. qwen3.5:4b.
6. Press Check local AI. It should say Ollama is ready and list installed models.
7. Press Save, return to chat, and send a message.

## Troubleshooting

- Cannot reach Ollama / connection refused: make sure the Ollama app is running and the setup script completed.
- Extension-origin / CORS error: check that the copied ID is exact, the user's OLLAMA_ORIGINS includes chrome-extension://YOUR_ID, and Ollama was fully exited and restarted.
- Model not found: run ollama pull qwen3.5:4b and use the exact same model name in Settings.
- Responses are slow or the PC reports memory pressure: try a smaller model such as qwen3.5:2b and close other memory-heavy apps.

## Official references

- Ollama Windows download: https://ollama.com/download/windows
- Ollama local API and OpenAI compatibility: https://docs.ollama.com/api/openai-compatibility
- Ollama CORS/origins and local server settings: https://docs.ollama.com/faq
