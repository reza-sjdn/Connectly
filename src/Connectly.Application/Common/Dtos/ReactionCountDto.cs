using Connectly.Domain.Entities.Reactions.Enums;

namespace Connectly.Application.Common.Dtos;

/// <summary>Viewer-neutral count, used in real-time events (every recipient works out "reacted by me" locally).</summary>
public record ReactionCountDto(ReactionType Type, int Count);
