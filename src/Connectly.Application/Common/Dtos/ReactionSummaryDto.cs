using Connectly.Domain.Entities.Reactions.Enums;

namespace Connectly.Application.Common.Dtos;

/// <summary>One reaction "chip" under a message: the emoji type, how many people used it, and whether I did.</summary>
public record ReactionSummaryDto(ReactionType Type, int Count, bool ReactedByMe);
