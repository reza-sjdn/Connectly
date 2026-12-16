# Edit & delete messages (Telegram-style)

Works in private chat and group chat. Hover a bubble and press **⋯** (or right-click it) → **Edit** / **Delete**.

## Rules
| | Private chat | Group chat |
|---|---|---|
| Edit | own messages, text or caption, within **48 h** | same |
| Voice messages | cannot be edited | same |
| Delete for me | any message (hides it only for me) | – |
| Delete for everyone | own messages, no time limit | own messages, or **any** message for group admins |

- Editing a text message to empty is refused (delete it instead). A photo/file/song caption may be cleared.
- Saving unchanged text is not an edit (no "edited" label).
- Deleting for everyone removes the row, the reactions (DB cascade) and the private file.
- Private chat: when both people used "delete for me", the row and file are removed too.
- Deleting the newest message moves the conversation's `LastMessageAtUtc` back to the previous message.
- Keyboard: **↑** in the empty input edits your last message, **Esc** cancels.

## API
- `PUT    /api/chat/messages/{id}` `{ content }` → `{ id, conversationId, content, editedAtUtc }`
- `DELETE /api/chat/messages/{id}?forEveryone=true|false` → 204 (default `false` = delete for me)
- `PUT    /api/groups/{groupId}/messages/{id}` `{ content }`
- `DELETE /api/groups/{groupId}/messages/{id}` → 204 (author or admin)
- `MessageDto` / `GroupMessageDto` got `editedAtUtc`.

## Real-time (SignalR)
`MessageEdited(change)`, `MessageDeleted({ id, conversationId })`, `GroupMessageEdited(change)`, `GroupMessageDeleted({ id, groupId })`.

## Migration
```bash
cd src/Connectly.Api
dotnet ef migrations add MessageEditDelete -p ../Connectly.Infrastructure -s . -o Persistence/Migrations
```
Adds `Messages.EditedAtUtc`, `Messages.HiddenForSender`, `Messages.HiddenForRecipient` and `GroupMessages.EditedAtUtc`.
