# Voice messages in chats (private + group)

Telegram-style: tap the microphone, talk, send. Works in **private chats** and **group chats**.

## How to apply
1. Unzip into the root of the repository (overwrites changed files, adds new ones).
2. Create the migration (adds one nullable column, `AttachmentWaveform`, to `Messages` and `GroupMessages`), from `src/Connectly.Api`:
   ```powershell
   $env:ASPNETCORE_ENVIRONMENT = "Development"
   dotnet ef migrations add VoiceMessages -p ../Connectly.Infrastructure -s . -o Persistence/Migrations
   ```
3. `dotnet build`, restart the API, restart `npm run dev`. No new NuGet or npm packages.

## What users get
* **Microphone button** where "Send" is while the message box is empty (as soon as you type, it turns back into Send).
* Click it: the message box becomes a recording bar with a pulsing dot, timer, live level bars, a **trash** (discard) and a **send** button. Max 10 minutes (auto-sends); under 1 second is dropped as an accidental tap.
* **Voice bubble**: round play/pause, waveform (click or drag to seek), time, **1× / 1.5× / 2×** speed, small save button. Loads on first play, only one voice/song plays at a time.
* The sender's own message plays from memory, no re-download.
* Uploads show immediately as a bubble with a progress ring (cancel / retry), in order with other uploads.
* Conversation list shows "🎤 Voice message". Reactions work on voice bubbles.

## API
Same endpoints as attachments, with two extra multipart fields:

| Field | Notes |
|---|---|
| `asVoice=true` | marks the upload as a voice message |
| `durationSeconds` | required for voice, 1 to 3600 |
| `waveform` | optional, base64 of 1-128 bytes (0-255 loudness each) |

`POST /api/chat/with/{userId}/attachments` and `POST /api/groups/{groupId}/attachments`.
Messages carry `attachment: { kind: "Voice", ..., durationSeconds, waveform }`. Downloads use the existing authorized endpoints.

## Security decisions
* Same private storage and membership checks as every attachment.
* With `asVoice`, the server still decides from the file's **bytes**: only audio-only WebM, Ogg, MP4/AAC, MP3 or WAV are accepted. Anything else (an image, an .exe) is rejected before it is written to disk.
* The file name and content type are chosen by the server (`voice-yyyyMMdd-HHmmss.webm|ogg|m4a`), served with `nosniff` and the sandbox CSP.
* Voice messages have no caption.

## Notes / limits
* `MessageKind.Voice = 5` fits the existing column; only the waveform column needs a migration.
* Recording needs **HTTPS** (or `localhost`) and the user's microphone permission.
* Chrome/Edge record WebM-Opus, Firefox Ogg-Opus, Safari MP4-AAC. Playback of a format the *listener's* browser lacks (e.g. WebM on an old Safari) fails with a message, but the file can still be saved.
* Chrome's WebM has no length in its header; the bubble uses the length measured while recording and works around seeking automatically.
* Behind IIS the request limit already set for attachments (50 MB) covers voice.
