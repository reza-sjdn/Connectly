using Connectly.Application.Common.Dtos;
using MediatR;

namespace Connectly.Application.Groups.Queries.GetGroupMessageAttachment;

public record GetGroupMessageAttachmentQuery(Guid GroupId, Guid MessageId) : IRequest<AttachmentContent>;
