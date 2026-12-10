using Connectly.Domain.Common;
using Connectly.Domain.Entities.Reactions.Enums;
using Connectly.Domain.Entities.UserProfiles;

namespace Connectly.Domain.Entities.Reactions;

/// <summary>
/// One user's reaction to one private message.
/// Composite key (MessageId, UserId): a user has at most one reaction per message.
/// </summary>
public class MessageReaction : HasCreatedAt
{
    public Guid MessageId { get; set; }
    public Guid UserId { get; set; }
    public UserProfile User { get; set; } = null!;
    public ReactionType Type { get; set; }
}
