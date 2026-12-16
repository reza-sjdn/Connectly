using MediatR;

namespace Connectly.Application.Chat.Commands.DeleteMessage;

/// <param name="ForEveryone">
/// true: remove the message for both people (sender only). false: "delete for me", hide it just for the caller
/// (sender or recipient).
/// </param>
public record DeleteMessageCommand(Guid MessageId, bool ForEveryone) : IRequest;
