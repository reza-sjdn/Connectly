using Connectly.Application.Common.Dtos;
using Connectly.Application.Common.Exceptions;
using Connectly.Application.Common.Interfaces;
using Connectly.Domain.Entities.Groups;
using Connectly.Domain.Entities.Groups.Enums;
using Microsoft.EntityFrameworkCore;

namespace Connectly.Application.Groups;

internal static class GroupMessageReactionProjection
{
    /// <summary>I must be an active member, and the message must belong to that group (otherwise 403 / 404).</summary>
    public static async Task RequireMessageAsync(IApplicationDbContext db, Guid groupId, Guid messageId, Guid me, CancellationToken ct)
    {
        await GroupAccess.RequireMemberAsync(db, groupId, me, ct);

        if (!await db.GroupMessages.AnyAsync(m => m.Id == messageId && m.GroupId == groupId, ct))
            throw new NotFoundException(nameof(GroupMessage), messageId);
    }

    /// <summary>Everyone who should see the live update: the group's active members.</summary>
    public static Task<List<Guid>> MemberIdsAsync(IApplicationDbContext db, Guid groupId, CancellationToken ct)
        => db.GroupMembers
            .Where(m => m.GroupId == groupId && m.Status == MembershipStatus.Active)
            .Select(m => m.UserId)
            .ToListAsync(ct);

    /// <summary>Reaction chips for many group messages with one query (used when loading chat history).</summary>
    public static async Task<Dictionary<Guid, IReadOnlyList<ReactionSummaryDto>>> SummariesAsync(
        IApplicationDbContext db, IReadOnlyCollection<Guid> messageIds, Guid me, CancellationToken ct)
    {
        if (messageIds.Count == 0) return new();
        var ids = messageIds.ToList();

        var rows = await db.GroupMessageReactions.AsNoTracking()
            .Where(r => ids.Contains(r.GroupMessageId))
            .GroupBy(r => new { r.GroupMessageId, r.Type })
            .Select(g => new { g.Key.GroupMessageId, g.Key.Type, Count = g.Count(), Mine = g.Count(r => r.UserId == me) > 0 })
            .ToListAsync(ct);

        return rows
            .GroupBy(r => r.GroupMessageId)
            .ToDictionary(
                g => g.Key,
                g => (IReadOnlyList<ReactionSummaryDto>)g
                    .OrderByDescending(x => x.Count).ThenBy(x => x.Type)
                    .Select(x => new ReactionSummaryDto(x.Type, x.Count, x.Mine))
                    .ToList());
    }

    public static async Task<IReadOnlyList<ReactionSummaryDto>> SummaryAsync(
        IApplicationDbContext db, Guid messageId, Guid me, CancellationToken ct)
    {
        var all = await SummariesAsync(db, [messageId], me, ct);
        return all.TryGetValue(messageId, out var summary) ? summary : [];
    }
}
