using Connectly.Application.Common.Dtos;

namespace Connectly.Application.Chat.Dtos;

public record MessageDto(
    Guid Id, Guid ConversationId, Guid SenderId, Guid RecipientId,
    string Content, DateTime CreatedAtUtc, DateTime? ReadAtUtc)
{
    /// <summary>Reaction chips under the message. Empty for a brand-new message; filled when history is loaded.</summary>
    public IReadOnlyList<ReactionSummaryDto> Reactions { get; init; } = [];

    /// <summary>When the sender last edited the text or caption; null if never edited.</summary>
    public DateTime? EditedAtUtc { get; init; }

    /// <summary>The file, photo or song of this message; null for a text message. Content is then the caption.</summary>
    public AttachmentDto? Attachment { get; init; }

    /// <summary>The quoted message when this one is a reply; null otherwise.</summary>
    public ReplyPreviewDto? ReplyTo { get; init; }
}
