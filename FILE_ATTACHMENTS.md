# Files, photos and music in chats (private + group)

Telegram-style: three different bubbles, save to Downloads, upload progress, works in **private chats** and **group chats**.

## How to apply
1. Unzip into the root of the repository (overwrites changed files, adds new ones).
2. Create the migration (adds columns to `Messages` and `GroupMessages`), from `src/Connectly.Api`:
   ```powershell
   $env:ASPNETCORE_ENVIRONMENT = "Development"
   dotnet ef migrations add ChatAttachments -p ../Connectly.Infrastructure -s . -o Persistence/Migrations
   ```
3. `dotnet build`, restart the API, restart `npm run dev`. No new NuGet or npm packages.

## What users get
* **Paperclip** in the message box, **drag & drop** onto the chat, or **paste** a screenshot. A dialog shows a preview, an optional caption and "Send as plain file". Up to 10 files, 50 MB each; each file becomes its own message (caption goes with the first).
* **Photo bubble**: image fills the bubble (no frame if there is no caption), click opens a full-screen viewer with a Save button.
* **Music bubble**: round play/pause, title, seek bar, time, small save button. The song loads on first play; only one plays at a time.
* **File bubble**: round button with download arrow -> progress ring (tap to cancel) -> file icon; name, size, extension. Saving goes to the browser's Downloads folder, and the "saved" state survives a reload.
* Uploads appear immediately as bubbles with a progress ring, can be cancelled or retried, and keep running if you switch chats.
* The conversation list shows "📷 Photo", "🎵 song.mp3", "📎 report.pdf".
* Reactions work on all bubble types.

## API
| Method | URL | Notes |
|---|---|---|
| POST | `/api/chat/with/{userId}/attachments` | multipart: `file`, optional `caption`, `width`, `height`, `durationSeconds`, `asFile` |
| GET | `/api/chat/messages/{messageId}/attachment?download=true` | participants only |
| POST | `/api/groups/{groupId}/attachments` | same fields, active members only |
| GET | `/api/groups/{groupId}/messages/{messageId}/attachment?download=true` | active members of that group only |

Messages now carry `attachment: { kind: Image|Audio|File, fileName, contentType, sizeBytes, width, height, durationSeconds }` (null for text); `content` is the caption.

## Security decisions
* Files live in a **private folder** (`Storage:PrivateRootPath`, default `private-uploads`), never under `/media`; the DB stores an opaque key. Every download checks participant / group membership (404 / 403 otherwise).
* The server decides photo / song / file from the **file's bytes**, not the browser's content type or extension. Unknown content is a plain file, always sent as `application/octet-stream` with `Content-Disposition: attachment`, `nosniff` and a sandbox CSP, so an uploaded .html or .svg can never run.
* File names are sanitized (path, control and invisible RTL-override characters removed).
* Responses are `Cache-Control: private, no-store`; the client fetches with the JWT and keeps blobs only in memory (cleared on logout).
* If the database save fails, the stored file is deleted.

## Notes / limits
* Max 50 MB (`ChatAttachmentFile.MaxBytes` + `MAX_FILE_BYTES` in `client/src/utils/attachments.js`). Behind IIS also raise `maxAllowedContentLength`.
* Files are not deleted when a message is deleted because chat messages cannot be deleted yet; add `DeletePrivateAsync` to that command when you build it.
* Playback depends on browser codecs (MP3, AAC, OGG, WAV, FLAC work in current browsers); otherwise the user can still save the song.

## Video (added later)
* MP4/M4V, MOV and WebM are detected from their bytes and get a video bubble: small clips (up to 5 MB) load by themselves so the first frame is the preview; larger ones show a dark cover with a play button, duration/size and a progress ring on first play. Native player controls, a save button on the bubble, and the "Send as plain file" option also applies. Conversation list shows "🎬 Video".
* No new migration: `MessageKind.Video = 4` fits the existing column. Browser playback depends on the codec (H.264/AAC MP4 and WebM are safe); otherwise the user can save the file.
