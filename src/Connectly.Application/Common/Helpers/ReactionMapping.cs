using Connectly.Application.Common.Dtos;
using Connectly.Domain.Entities.Reactions.Enums;

namespace Connectly.Application.Common.Helpers;

internal static class ReactionMapping
{
    public static ReactionsChangedDto ToChange(
        this IReadOnlyList<ReactionSummaryDto> summaries, Guid messageId, Guid actorId, ReactionType? actorReaction)
        => new(messageId, actorId, actorReaction, summaries.Select(s => new ReactionCountDto(s.Type, s.Count)).ToList());
}
