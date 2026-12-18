using Connectly.Application.Chat.Dtos;
using Connectly.Application.Common.Dtos;
using Connectly.Application.Common.Helpers;
using MediatR;

namespace Connectly.Application.Chat.Commands.SendAttachment;

/// <summary>Sends one file / photo / song to another user. Caption is optional.</summary>
public record SendAttachmentCommand(
    Guid RecipientId, FileUpload File, string? Caption, int? Width, int? Height, int? DurationSeconds, bool AsFile,
    bool AsVoice = false, string? Waveform = null, Guid? ReplyToMessageId = null)
    : IRequest<MessageDto>, IAttachmentCommand;
