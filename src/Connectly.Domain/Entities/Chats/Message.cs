using Connectly.Domain.Common;
using Connectly.Domain.Entities.Chats.Enums;

namespace Connectly.Domain.Entities.Chats;

public class Message : MiddleBaseEntity
{
    public Guid ConversationId { get; set; }
    public Conversation Conversation { get; set; } = null!;
    public Guid SenderId { get; set; }

    /// <summary>The text, or the caption when the message carries an attachment (may then be empty).</summary>
    public string Content { get; set; } = string.Empty;
    public DateTime? ReadAtUtc { get; set; }   // set when the recipient opens the conversation

    /// <summary>Set when the sender edits the text or caption. Null = never edited.</summary>
    public DateTime? EditedAtUtc { get; set; }

    /// <summary>"Delete for me": the sender no longer sees this message. The row stays for the other person.</summary>
    public bool HiddenForSender { get; set; }

    /// <summary>"Delete for me": the recipient no longer sees this message. The row stays for the sender.</summary>
    public bool HiddenForRecipient { get; set; }

    /// <summary>
    /// The message this one replies to (Telegram-style reply), in the same conversation. Null = not a reply.
    /// Deliberately NOT a foreign key: when the original is deleted the id stays, and the reply shows "Deleted message".
    /// </summary>
    public Guid? ReplyToMessageId { get; set; }

    // ---- attachment (all null for a text message) ----
    public MessageKind Kind { get; set; } = MessageKind.Text;
    /// <summary>Key of the file in private storage (never a public URL). Downloads go through an authorized endpoint.</summary>
    public string? AttachmentKey { get; set; }
    public string? AttachmentFileName { get; set; }
    public string? AttachmentContentType { get; set; }
    public long? AttachmentSize { get; set; }
    public int? AttachmentWidth { get; set; }            // images
    public int? AttachmentHeight { get; set; }           // images
    public int? AttachmentDurationSeconds { get; set; }  // audio
    /// <summary>Voice messages: loudness bars for the bubble, base64 of up to 128 bytes (0-255 each). Null otherwise.</summary>
    public string? AttachmentWaveform { get; set; }
}
