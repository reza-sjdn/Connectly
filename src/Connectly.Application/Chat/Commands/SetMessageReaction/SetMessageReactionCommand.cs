using Connectly.Application.Common.Dtos;
using Connectly.Domain.Entities.Reactions.Enums;
using MediatR;

namespace Connectly.Application.Chat.Commands.SetMessageReaction;

/// <summary>Sets (or switches) my reaction to a private message. Returns the message's updated reaction chips.</summary>
public record SetMessageReactionCommand(Guid MessageId, ReactionType Type) : IRequest<IReadOnlyList<ReactionSummaryDto>>;
