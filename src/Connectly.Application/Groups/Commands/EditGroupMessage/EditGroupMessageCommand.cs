using Connectly.Application.Groups.Models;
using MediatR;

namespace Connectly.Application.Groups.Commands.EditGroupMessage;

public record EditGroupMessageCommand(Guid GroupId, Guid MessageId, string Content) : IRequest<GroupMessageEditedDto>;
