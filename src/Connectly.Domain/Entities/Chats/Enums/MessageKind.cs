namespace Connectly.Domain.Entities.Chats.Enums;

/// <summary>
/// What a chat message carries. Text = 0 so every message that existed before attachments were introduced
/// is automatically a text message. Used by private chat and group chat.
/// </summary>
public enum MessageKind
{
    Text = 0,
    Image = 1,
    Audio = 2,
    File = 3,
    Video = 4,
    /// <summary>A recorded voice message (Telegram-style bubble with a waveform). Added later, so no data migration is needed.</summary>
    Voice = 5
}
