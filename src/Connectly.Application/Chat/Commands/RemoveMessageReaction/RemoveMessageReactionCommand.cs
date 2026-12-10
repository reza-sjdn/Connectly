using Connectly.Application.Common.Dtos;
using MediatR;

namespace Connectly.Application.Chat.Commands.RemoveMessageReaction;

/// <summary>Removes my reaction from a private message (no-op if I had none). Returns the updated chips.</summary>
public record RemoveMessageReactionCommand(Guid MessageId) : IRequest<IReadOnlyList<ReactionSummaryDto>>;
