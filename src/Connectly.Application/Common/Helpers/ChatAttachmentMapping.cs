using Connectly.Application.Common.Dtos;
using Connectly.Domain.Entities.Chats.Enums;

namespace Connectly.Application.Common.Helpers;

public static class ChatAttachmentMapping
{
    /// <summary>Null for a text message. Used inside query projections for private and group messages.</summary>
    public static AttachmentDto? ToDto(
        string? key, MessageKind kind, string? fileName, string? contentType, long? size,
        int? width, int? height, int? durationSeconds, string? waveform)
        => key is null
            ? null
            : new AttachmentDto(kind, fileName ?? "file", contentType ?? "application/octet-stream", size ?? 0,
                width, height, durationSeconds, waveform);

    public static AttachmentDto ToDto(this StoredAttachment s)
        => new(s.Kind, s.FileName, s.ContentType, s.Size, s.Width, s.Height, s.DurationSeconds, s.Waveform);

    /// <summary>The one-line text shown in the conversation list: the caption, or a label for the file.</summary>
    public static string? Preview(MessageKind kind, string? fileName, string? content)
    {
        if (kind == MessageKind.Text) return content;
        var icon = kind switch { MessageKind.Image => "📷", MessageKind.Audio => "🎵", MessageKind.Video => "🎬", MessageKind.Voice => "🎤", _ => "📎" };
        if (!string.IsNullOrWhiteSpace(content)) return $"{icon} {content}";
        return kind switch
        {
            MessageKind.Image => $"{icon} Photo",
            MessageKind.Video => $"{icon} Video",
            MessageKind.Voice => $"{icon} Voice message",
            _ => $"{icon} {fileName ?? "File"}"
        };
    }
}
