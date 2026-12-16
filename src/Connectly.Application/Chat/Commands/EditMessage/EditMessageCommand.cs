using Connectly.Application.Chat.Dtos;
using MediatR;

namespace Connectly.Application.Chat.Commands.EditMessage;

public record EditMessageCommand(Guid MessageId, string Content) : IRequest<MessageEditedDto>;
