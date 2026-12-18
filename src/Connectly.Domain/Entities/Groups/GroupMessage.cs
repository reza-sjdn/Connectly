using Connectly.Domain.Common;
using Connectly.Domain.Entities.Chats.Enums;
using Connectly.Domain.Entities.UserProfiles;

namespace Connectly.Domain.Entities.Groups;

/// <summary>Group chat room message (members only).</summary>
public class GroupMessage : MiddleBaseEntity
{
    public Guid GroupId { get; set; }
    public Guid SenderId { get; set; }
    public UserProfile Sender { get; set; } = null!;

    /// <summary>The text, or the caption when the message carries an attachment (may then be empty).</summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>Set when the sender edits the text or caption. Null = never edited.</summary>
    public DateTime? EditedAtUtc { get; set; }

    /// <summary>
    /// The group message this one replies to (same group). Null = not a reply.
    /// Deliberately NOT a foreign key: when the original is deleted the id stays, and the reply shows "Deleted message".
    /// </summary>
    public Guid? ReplyToMessageId { get; set; }

    // ---- attachment (all null for a text message) ----
    public MessageKind Kind { get; set; } = MessageKind.Text;
    public string? AttachmentKey { get; set; }
    public string? AttachmentFileName { get; set; }
    public string? AttachmentContentType { get; set; }
    public long? AttachmentSize { get; set; }
    public int? AttachmentWidth { get; set; }
    public int? AttachmentHeight { get; set; }
    public int? AttachmentDurationSeconds { get; set; }
    /// <summary>Voice messages: loudness bars for the bubble, base64 of up to 128 bytes (0-255 each). Null otherwise.</summary>
    public string? AttachmentWaveform { get; set; }
}
