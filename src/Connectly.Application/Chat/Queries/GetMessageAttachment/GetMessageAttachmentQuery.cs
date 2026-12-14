using Connectly.Application.Common.Dtos;
using MediatR;

namespace Connectly.Application.Chat.Queries.GetMessageAttachment;

public record GetMessageAttachmentQuery(Guid MessageId) : IRequest<AttachmentContent>;
