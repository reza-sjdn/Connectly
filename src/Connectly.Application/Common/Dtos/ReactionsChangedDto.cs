using Connectly.Domain.Entities.Reactions.Enums;

namespace Connectly.Application.Common.Dtos;

/// <summary>
/// Real-time payload: the message's authoritative reaction counts after someone changed their reaction.
/// ActorReaction is what the actor now has (null = they removed it).
/// </summary>
public record ReactionsChangedDto(
    Guid MessageId, Guid ActorId, ReactionType? ActorReaction, IReadOnlyList<ReactionCountDto> Counts);
