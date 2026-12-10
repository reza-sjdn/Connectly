using Connectly.Domain.Common;
using Connectly.Domain.Entities.Reactions.Enums;
using Connectly.Domain.Entities.UserProfiles;

namespace Connectly.Domain.Entities.Reactions;

/// <summary>
/// One member's reaction to one group chat message.
/// Composite key (GroupMessageId, UserId): a user has at most one reaction per message.
/// </summary>
public class GroupMessageReaction : HasCreatedAt
{
    public Guid GroupMessageId { get; set; }
    public Guid UserId { get; set; }
    public UserProfile User { get; set; } = null!;
    public ReactionType Type { get; set; }
}
