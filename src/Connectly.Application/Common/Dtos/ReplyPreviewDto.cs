using Connectly.Domain.Entities.Chats.Enums;

namespace Connectly.Application.Common.Dtos;

/// <summary>
/// The quoted message shown above a reply (Telegram-style). No file URL and no bytes: only enough to draw
/// "Name / 📷 Photo / caption". When the original no longer exists (or is hidden for the viewer) IsDeleted is true
/// and every other field is empty, so the reply keeps its place and shows "Deleted message".
/// </summary>
public record ReplyPreviewDto(
    Guid Id,
    bool IsDeleted,
    Guid? SenderId = null,
    string? SenderName = null,
    MessageKind Kind = MessageKind.Text,
    /// <summary>The text, or the caption of a photo / file / song (shortened). Empty for voice messages and caption-less files.</summary>
    string? Text = null,
    string? FileName = null,
    int? DurationSeconds = null);
