using Connectly.Application.Common.Dtos;
using Connectly.Domain.Entities.Reactions.Enums;
using MediatR;

namespace Connectly.Application.Groups.Commands.SetGroupMessageReaction;

/// <summary>Sets (or switches) my reaction to a group chat message. Returns the message's updated reaction chips.</summary>
public record SetGroupMessageReactionCommand(Guid GroupId, Guid MessageId, ReactionType Type)
    : IRequest<IReadOnlyList<ReactionSummaryDto>>;
