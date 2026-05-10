# AriyaPet

AriyaPet is a Windows desktop pet for a self-hosted [Hermes Agent](https://github.com/NousResearch/hermes-agent) Runs API server. It is built with WPF / .NET 8 and ships as a real Windows executable: **`AriyaPet.exe`**.

Current client features:

- Transparent always-on-top desktop pet window.
- Advanced dark chat UI with user/assistant bubbles.
- Hermes Runs API integration: `POST /v1/runs`, `GET /v1/runs/{run_id}/events`, `POST /v1/runs/{run_id}/stop`.
- Live SSE rendering for reasoning, tool progress, streamed deltas, completion, failure, and cancellation.
- File attachments:
  - text/code/Markdown files are appended to the prompt;
  - images are sent as multimodal `image_url` data URLs when the server supports multimodal input.
- Voice input via configurable OpenAI Whisper-compatible STT endpoint.
- Remote TTS playback via Hermes `POST /v1/audio/speech`.
- Audio/voice bubbles for synthesized replies.
- Chat history viewer backed by JSONL.
- Live log viewer with export.
- DPAPI-protected local storage for Hermes API key and optional STT API key.

---

## 1. Prerequisites

- Windows 10 / 11 x64 for the client.
- A Hermes Agent API server reachable from the client over Tailscale or another private network.
- .NET 8 SDK only if you build from source. Release artifacts include the runtime when published by CI.

Do **not** expose the Hermes API server directly to the public internet. Use Tailscale/ACLs/firewalling and a long `API_SERVER_KEY`.

---

## 2. Configure Hermes API Server

On the host running Hermes, enable the API server and bind it to an address reachable from the Windows client:

```bash
export API_SERVER_ENABLED=true
export API_SERVER_HOST=0.0.0.0
export API_SERVER_PORT=8642
export API_SERVER_KEY=<choose-a-long-random-token>
```

Useful checks from a trusted client:

```bash
curl -H "Authorization: Bearer <API_SERVER_KEY>" \
  http://<tailscale-ip>:8642/v1/capabilities
```

AriyaPet's remote TTS requires this Hermes capability:

```http
POST /v1/audio/speech
Authorization: Bearer <API_SERVER_KEY>
Content-Type: application/json

{"text":"hello"}
```

The endpoint should return binary audio (`audio/ogg`, `audio/mpeg`, `audio/wav`, etc.). If your Hermes checkout does not advertise `audio_speech` in `/v1/capabilities`, update/apply the matching Hermes API Server patch before enabling Auto TTS in AriyaPet.

---

## 3. Configure AriyaPet

1. Download `AriyaPet-win-x64.zip` from GitHub Actions or a GitHub Release.
2. Extract it anywhere. Keep `AriyaPet.exe` and the `assets/` folder together.
3. Launch **`AriyaPet.exe`**.
4. Open **Settings** and set:
   - **Hermes Base URL**: `http://<tailscale-ip>:8642`
   - **Hermes API Key**: the same value as `API_SERVER_KEY`
   - **Model**: optional server-side model override
   - **Instructions**: optional per-run instruction/system prompt
   - **Auto TTS**: enable if the server supports `/v1/audio/speech`
   - **STT endpoint**: optional OpenAI Whisper-compatible `/v1/audio/transcriptions`
   - **STT API Key**: optional, only if your STT endpoint requires it
   - **Attachment limit**: per-file MB limit
5. Click **Save**.

Storage paths:

- Settings: `%APPDATA%\AriyaPet\settings.json`
- Hermes API key: `%APPDATA%\AriyaPet\api.key.dat` encrypted by Windows DPAPI
- STT API key: `%APPDATA%\AriyaPet\stt.key.dat` encrypted by Windows DPAPI
- History: `%APPDATA%\AriyaPet\history.jsonl`
- Logs: `%APPDATA%\AriyaPet\logs\ariya-pet.log`
- TTS audio cache: `%APPDATA%\AriyaPet\audio\`

---

## 4. Using the pet

- Type a message and press **Send** or `Enter`.
- Use `Shift+Enter` for a newline.
- Click **📎 文件** or drag files onto the window to attach files.
- Click **🎙 语音** to select an audio file and transcribe it through the configured STT endpoint.
- Click **🔊 TTS** to synthesize/play the latest assistant reply.
- Enable **Auto TTS** in Settings to synthesize assistant replies automatically.
- Click **History** to view recent chat records.
- Click **Log** to tail/export live logs.
- Click **Stop** to request server-side run cancellation and stop the local stream.

---

## 5. Build from source

```powershell
dotnet restore AriyaPet.sln
dotnet build AriyaPet.sln -c Release
dotnet publish src/AriyaPet.App/AriyaPet.App.csproj `
  -c Release -r win-x64 --self-contained true `
  -o publish/AriyaPet
publish\AriyaPet\AriyaPet.exe
```

The CI workflow `.github/workflows/build-windows.yml` publishes a Windows artifact named **`AriyaPet-win-x64`**.

---

## 6. Troubleshooting

- **"Hermes base URL is not configured."**
  - Open Settings and set the Hermes Base URL.
- **401 / 403 from Hermes**
  - The saved Hermes API key does not match `API_SERVER_KEY`.
- **Connection timeout**
  - Check Tailscale, firewall rules, and `API_SERVER_HOST=0.0.0.0`.
- **No TTS / 404 on `/v1/audio/speech`**
  - The Hermes server does not include the remote TTS endpoint yet.
- **Voice transcription fails**
  - Configure a reachable STT endpoint and optional STT API key in Settings.
- **Images are rejected**
  - The Hermes API Server must support multimodal content parts on `/v1/runs`.
- **Avatar stays idle**
  - Ensure `assets/ariya/*.png` exists next to `AriyaPet.exe`.
