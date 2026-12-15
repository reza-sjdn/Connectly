using Connectly.Domain.Entities.Chats.Enums;

namespace Connectly.Application.Common.Dtos;

/// <summary>
/// The file part of a chat message. There is no URL on purpose: the client downloads it from
/// the message's authorized "attachment" endpoint (private chat or group chat).
/// </summary>
public record AttachmentDto(
    MessageKind Kind, string FileName, string ContentType, long SizeBytes,
    int? Width, int? Height, int? DurationSeconds, string? Waveform = null);

/// <summary>A file read from private storage, ready to be streamed to the client.</summary>
public sealed record AttachmentContent(Stream Content, string ContentType, string FileName, MessageKind Kind);
