using MediatR;

namespace Connectly.Application.Groups.Commands.DeleteGroupMessage;

public record DeleteGroupMessageCommand(Guid GroupId, Guid MessageId) : IRequest;
