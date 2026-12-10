using Connectly.Domain.Entities.Reactions.Enums;

namespace Connectly.Application.Common.Dtos;

/// <summary>Who reacted with what (the "who reacted" list).</summary>
public record ReactionDetailDto(AuthorDto User, ReactionType Type);
