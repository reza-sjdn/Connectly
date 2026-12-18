using Connectly.Application.Common.Dtos;
using Connectly.Application.Common.Helpers;
using Connectly.Application.Groups.Models;
using MediatR;

namespace Connectly.Application.Groups.Commands.SendGroupAttachment;

/// <summary>Sends one file / photo / song to a group's chat (active members only). Caption is optional.</summary>
public record SendGroupAttachmentCommand(
    Guid GroupId, FileUpload File, string? Caption, int? Width, int? Height, int? DurationSeconds, bool AsFile,
    bool AsVoice = false, string? Waveform = null, Guid? ReplyToMessageId = null)
    : IRequest<GroupMessageDto>, IAttachmentCommand;
