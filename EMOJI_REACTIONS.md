# Emoji in chats: message reactions + emoji-mart picker

Works in **private chats** and **group chats**.

* **Reactions**: hover a message (on touch screens the small smiley is always visible), press the smiley and choose
  Heart, Like, Smile, Laugh, Wow, Sad, Angry or Thanks. Pick the same one again to remove it, pick another to switch.
  One reaction per person per message. Chips under the message show the counts; click a chip to see who reacted.
  Everything updates live for everyone in the conversation (SignalR).
* **Emoji picker** in the message box, built with [emoji-mart](https://github.com/missive/emoji-mart) (search, categories,
  skin tones, frequently used): insert any emoji into the text you are typing. Frontend only.
  A message that contains only 1 to 3 emojis is shown large, without a bubble.

## How to apply

1. Unzip this archive **into the root of your Connectly repository** (the folder that contains `src` and `client`).
   It overwrites 14 existing files and adds 32 new ones (list at the bottom).
   (If you changed those 14 files after sending me the project, apply `emoji-reactions.patch` instead:
   `git apply --ignore-whitespace emoji-reactions.patch`, or merge by hand.)
2. Create the migration (new tables `MessageReactions` and `GroupMessageReactions`), from `src/Connectly.Api`:
   ```powershell
   $env:ASPNETCORE_ENVIRONMENT = "Development"
   dotnet ef migrations add MessageReactions -p ../Connectly.Infrastructure -s . -o Persistence/Migrations
   ```
   It is applied automatically when the API starts in Development. No new NuGet packages are needed.
3. Install the two new npm packages (`emoji-mart` and `@emoji-mart/data`, already added to `client/package.json`):
   ```powershell
   cd client
   npm install
   ```
4. `dotnet build`, restart the API, and restart `npm run dev`.

## API

| Method | URL | Body | Returns |
|---|---|---|---|
| PUT | `/api/chat/messages/{messageId}/reaction` | `{ "type": "Heart" }` | updated chips |
| DELETE | `/api/chat/messages/{messageId}/reaction` | - | updated chips |
| GET | `/api/chat/messages/{messageId}/reactions` | - | who reacted |
| PUT | `/api/groups/{groupId}/messages/{messageId}/reaction` | `{ "type": "Heart" }` | updated chips |
| DELETE | `/api/groups/{groupId}/messages/{messageId}/reaction` | - | updated chips |
| GET | `/api/groups/{groupId}/messages/{messageId}/reactions` | - | who reacted |

`type` is one of `Heart, Like, Smile, Laugh, Wow, Sad, Angry, Thanks`.
Chips look like `[{ "type": "Heart", "count": 2, "reactedByMe": true }]`.
Message history (`GET .../messages`) now includes a `reactions` array on every message.

SignalR events (server to client): `MessageReactionsChanged` and `GroupMessageReactionsChanged`, payload
`{ messageId, actorId, actorReaction, counts: [{ type, count }] }`.

## Design notes

* The database stores only the reaction **type** (an enum, like your other enums). The emoji glyphs live in
  `client/src/utils/reactions.js`, so you can change or add looks without a migration.
  To add a new reaction: add it to `ReactionType`, add it to the `REACTIONS` array (same order), done.
* Primary key `(MessageId, UserId)` makes "one reaction per user per message" a database guarantee. A double click
  that races is handled (insert fails, then it switches to an update).
* Security: private chat = only the two participants; group chat = active members of that group and the message
  must belong to that group. Anything else is a 404 / 403, so message ids cannot be probed.
* Real-time sends authoritative **counts** (not deltas), so a missed event can never make the numbers drift.
  Each client works out "reacted by me" locally, which keeps one payload for every recipient.
* Reactions deliberately do not create rows in the Notifications table (no bell badge for every emoji).
* The picker uses the core `emoji-mart` package, not `@emoji-mart/react`: that wrapper only declares support for
  React 16-18, so `npm install` would fail with a peer-dependency error on your React 19. It is loaded on first open
  (dynamic import), so its emoji data is not part of the main bundle. The 8 fixed reaction emojis on messages are
  still the small custom bar, because they map 1:1 to the server's `ReactionType` enum.

## Test checklist

1. Two accounts, two browsers. React to a message in a private chat: the other browser shows the chip instantly.
2. Switch your reaction, remove it by picking the same emoji again, remove it from the "who reacted" dialog.
3. Same in a group chat with three members. Confirm a non-member gets 403 when calling the group endpoint.
4. Reload the page: the chips are still there (history carries them).
5. Send a message that is just `❤️` or `😂😂`: it renders large.
6. Open the emoji button in the message box: search for "heart", pick a few emojis in a row, change the skin tone.

## Files

New (32): see `src/Connectly.Domain/Entities/Reactions/*`, `Connectly.Application/Chat/**` (reaction commands, query,
projection), `Connectly.Application/Groups/**` (same for groups), `Connectly.Application/Common/Dtos/Reaction*.cs`,
`Connectly.Application/Common/Helpers/ReactionMapping.cs`, two EF configurations, `SetReactionRequest.cs`, and the
client files `utils/reactions.js`, `utils/emoji.js`, `components/ReactableBubble.jsx`, `ReactionDetails.jsx`, `EmojiPicker.jsx`.

Modified (14): `client/package.json`, `ChatThread.jsx`, `GroupChat.jsx`, `styles.css`, `ChatController.cs`, `GroupsController.cs`,
`SignalRNotifier.cs`, `MessageDto.cs`, `GroupMessageDto.cs`, `GetMessagesWithQueryHandler.cs`,
`GetGroupMessagesQueryHandler.cs`, `IApplicationDbContext.cs`, `IRealtimeNotifier.cs`, `AppDbContext.cs`.
