# Project status

Current snapshot: full application source implementation (not yet verified by a Windows build in this Linux-based authoring environment).

- [x] WPF app shell and floating assistant window
- [x] Global hotkey registration/unregistration with conflict handling and configurable key/modifiers
- [x] Single-instance guard
- [x] System Tray menu and hide-on-close lifecycle
- [x] OpenAI-compatible streaming chat service and request cancellation
- [x] Windows Credential Manager API-key storage
- [x] SQLite conversations/messages persistence
- [x] Conversation switching, creating, clearing
- [x] Settings for endpoint/model/hotkey/always-on-top/startup
- [x] Markdown basics and code blocks
- [x] Windows startup registry toggle (per-user)
- [x] Windows CI workflow and self-contained publish script
- [ ] Windows build and runtime test (requires Windows + .NET 10 SDK)
- [ ] Package signing / installer (not included; publish output is standalone EXE)

Do not represent this project as production-tested until the Windows CI build and manual smoke test pass.
