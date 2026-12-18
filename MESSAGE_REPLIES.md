# Reply to messages (Telegram-style)

Works in private chat and group chat, for **every kind of message**: text, photo, video, song, voice message, file.
Hover a bubble and press **↩** (or **⋯ → Reply**, or right-click). A "Reply to …" bar appears above the input;
whatever you send next (text, files, photos, songs, a voice recording) is sent as a reply. The reply shows the quoted
message above its bubble; click the quote to jump to the original (older pages are loaded if it is far back).

## Rules
- You can only reply to a message of the **same conversation / group**. The server checks it (400 otherwise), so a
  reply can never quote a message of someone else's chat.
- Private chat: a message you removed with "delete for me" cannot be replied to.
- Sending several files at once: only the **first** file carries the reply (like the caption).
- **Esc** cancels the reply. Starting an edit cancels the reply (and the other way round).
- If the original is deleted (for everyone, or "for me"), replies stay and show *Deleted message*.
  If the original is edited, the quote updates live. Both also work after a reload.
- `Messages.ReplyToMessageId` / `GroupMessages.ReplyToMessageId` is deliberately **not** a foreign key: that is what lets
  the reply survive the deletion of the original without cascades or extra delete logic.
- The quote carries no file and no URL: only sender name, kind, a shortened text/caption (120 chars) and the file name.
  Photos / songs / voice are shown as "📷 Photo", "🎵 Song", "🎤 Voice message", "📎 name.pdf" (+ caption if any).

## API
- `POST /api/chat/with/{userId}/messages` `{ content, replyToMessageId? }`
- `POST /api/chat/with/{userId}/attachments` multipart, extra field `replyToMessageId`
- `POST /api/groups/{groupId}/messages` `{ content, replyToMessageId? }`
- `POST /api/groups/{groupId}/attachments` multipart, extra field `replyToMessageId`
- `MessageDto` / `GroupMessageDto` got `replyTo`:
  `{ id, isDeleted, senderId, senderName, kind, text, fileName, durationSeconds }` (null when not a reply;
  when `isDeleted` is true all other fields are empty). It is also in the SignalR `MessageReceived` / `GroupMessageReceived` payloads.

## Code map
- Domain: `ReplyToMessageId` on `Message` and `GroupMessage`
- Application: `Common/Dtos/ReplyPreviewDto.cs`, `Common/Helpers/ReplyPreviews.cs` (validation + building quotes),
  send commands/handlers, `GetMessagesWith` and `GetGroupMessages` (quotes are loaded with one extra query per page)
- Client: `ReplyQuote.jsx` (quote + `ReplyBar`), `ReactableBubble.jsx` (Reply button/menu), `ChatThread.jsx`, `GroupChat.jsx`,
  `useAttachmentFlow.js` (`replyToId`), `utils/messages.js` (`jumpToMessage`, live edit/delete of quotes)

## Migration
A hand-written migration is included: `20261217120000_MessageReplies.cs` (adds the two nullable columns; the snapshot is updated).
Just run the app (Development applies migrations) or `dotnet ef database update -p ../Connectly.Infrastructure -s .`.
If you prefer EF to generate it: delete that file, revert the two `ReplyToMessageId` blocks in `AppDbContextModelSnapshot.cs`
and run `dotnet ef migrations add MessageReplies -p ../Connectly.Infrastructure -s . -o Persistence/Migrations`.
