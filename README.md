# AriyaPet

A small Windows desktop pet that talks to a self-hosted [Hermes Agent](https://github.com/NousResearch/hermes-agent) Runs API server. Built on WPF / .NET 8. The app surfaces tool activity, reasoning, and streamed messages from a remote agent run as avatar state changes and an inline speech bubble.

The shipped binary is a real Windows executable: **`AriyaPet.exe`**. There is no `.bat` or `.py` launcher.

---

## 1. Prerequisites

- A Windows 10 / 11 machine (x64) for the client.
- A separate machine (Linux / macOS / Windows) running the Hermes Runs API server, reachable from the client over [Tailscale](https://tailscale.com/) (or any other private network you control).
- .NET 8 SDK is **only** required if you plan to build from source. Released artifacts are self-contained and bundle the .NET runtime.

---

## 2. Configure the Hermes Runs API server (Tailscale)

On the host running Hermes, enable the Runs API server and make it bind to the Tailscale interface. The MVP expects a server reachable at `http://<tailscale-ip>:8642` with a static bearer key.

Set the following environment variables before starting Hermes:

```bash
export API_SERVER_ENABLED=true
export API_SERVER_HOST=0.0.0.0
export API_SERVER_PORT=8642
export API_SERVER_KEY=<choose-a-long-random-token>
```

Notes:

- `API_SERVER_HOST=0.0.0.0` is required so Hermes listens on the Tailscale interface and not just `127.0.0.1`. Tailscale's MagicDNS / ACLs are what keep the port private — do **not** expose it to the public internet.
- `API_SERVER_KEY` is sent by the client as `Authorization: Bearer <token>`. Pick something long and random, e.g. `openssl rand -hex 32`.
- Confirm the Tailscale IP of the server with `tailscale ip -4` and verify the API is reachable from the client with `curl -H "Authorization: Bearer <token>" http://<tailscale-ip>:8642/v1/capabilities`.

---

## 3. Configure the AriyaPet client

1. Download `AriyaPet-win-x64.zip` from the GitHub Actions **build-windows** workflow (Artifacts panel) or from a release.
2. Extract anywhere — keep `AriyaPet.exe` and the `assets/` folder side by side.
3. Double-click **`AriyaPet.exe`** to launch. The pet appears in the bottom-right of the primary screen.
4. Right-click the avatar (or click **Settings**) and fill in:
   - **Hermes Base URL**: `http://<tailscale-ip>:8642`
   - **API Key**: the same value you chose for `API_SERVER_KEY`
   - **Instructions** (optional): system prompt prepended to every run
   - **Model** (optional): override the server's default model
5. Click **Save**. The API key is encrypted with Windows DPAPI and stored at `%APPDATA%\AriyaPet\api.key.dat`. The other settings are written as JSON to `%APPDATA%\AriyaPet\settings.json`.

---

## 4. How streaming works

AriyaPet does **not** use WebView2 or a browser `EventSource`. The SSE stream from `GET /v1/runs/{id}/events` is consumed directly by a C# `HttpClient` (`HermesSseClient`) with the `Authorization: Bearer <token>` header attached. Events of type `reasoning.available`, `tool.started`, `tool.completed`, `message.delta`, `run.completed`, `run.failed`, and `run.cancelled` drive the avatar state machine and the speech bubble. The **Stop** button calls `POST /v1/runs/{id}/stop` before cancelling the local stream.

---

## 5. Build from source (optional)

```powershell
dotnet restore AriyaPet.sln
dotnet build AriyaPet.sln -c Release
dotnet publish src/AriyaPet.App/AriyaPet.App.csproj `
  -c Release -r win-x64 --self-contained true `
  -o publish/AriyaPet
publish\AriyaPet\AriyaPet.exe
```

The same publish command runs in CI — see `.github/workflows/build-windows.yml`. The CI job uploads an artifact named **`AriyaPet-win-x64`** containing `AriyaPet.exe`, the .NET 8 runtime, and the `assets/ariya/*.png` avatar bitmaps.

---

## 6. MVP scope

Currently shipped:

- WPF transparent always-on-top window with PNG avatar swap per state.
- Hermes Run create + SSE event streaming over Tailscale.
- DPAPI-protected API key, JSON settings.
- Window position persistence.

Out of scope for the MVP (placeholder hooks exist in `Services/TtsService.cs` and `Services/SttService.cs` and report `IsEnabled = false`):

- Text-to-speech playback of message deltas.
- Speech-to-text input via microphone.
- Multi-pet / multi-monitor layout.
- Auto-update.

---

## 7. Troubleshooting

| Symptom | Likely cause |
|---|---|
| "Hermes base URL is not configured." | Open Settings and set the base URL. |
| 401 / 403 from the server | API key mismatch — verify `API_SERVER_KEY` on the host equals the value saved in Settings. |
| No connection / timeout | Tailscale not running on either side, or `API_SERVER_HOST` left at `127.0.0.1`. |
| Avatar shows the idle PNG only | Check that `assets/ariya/*.png` is next to `AriyaPet.exe` in the install folder. |
