using Connectly.Domain.Entities.Reactions.Enums;

namespace Connectly.Api.Controllers;

/// <summary>Body of PUT .../reaction. The type travels as a string, e.g. { "type": "Heart" }.</summary>
public record SetReactionRequest(ReactionType Type);
