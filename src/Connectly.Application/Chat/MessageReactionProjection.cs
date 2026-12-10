using Connectly.Application.Common.Dtos;
using Connectly.Application.Common.Exceptions;
using Connectly.Application.Common.Interfaces;
using Connectly.Domain.Entities.Chats;
using Microsoft.EntityFrameworkCore;

namespace Connectly.Application.Chat;

internal static class MessageReactionProjection
{
    /// <summary>
    /// Returns the two participants of the message's conversation, but only when I am one of them.
    /// Anything else is a 404, so nobody can probe message ids of other people's chats.
    /// </summary>
    public static async Task<Guid[]> RequireParticipantsAsync(IApplicationDbContext db, Guid messageId, Guid me, CancellationToken ct)
    {
        var pair = await db.Messages.AsNoTracking()
            .Where(m => m.Id == messageId && (m.Conversation.UserAId == me || m.Conversation.UserBId == me))
            .Select(m => new { m.Conversation.UserAId, m.Conversation.UserBId })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException(nameof(Message), messageId);

        return [pair.UserAId, pair.UserBId];
    }

    /// <summary>Reaction chips for many messages with one query (used when loading chat history).</summary>
    public static async Task<Dictionary<Guid, IReadOnlyList<ReactionSummaryDto>>> SummariesAsync(
        IApplicationDbContext db, IReadOnlyCollection<Guid> messageIds, Guid me, CancellationToken ct)
    {
        if (messageIds.Count == 0) return new();
        var ids = messageIds.ToList();

        var rows = await db.MessageReactions.AsNoTracking()
            .Where(r => ids.Contains(r.MessageId))
            .GroupBy(r => new { r.MessageId, r.Type })
            .Select(g => new { g.Key.MessageId, g.Key.Type, Count = g.Count(), Mine = g.Count(r => r.UserId == me) > 0 })
            .ToListAsync(ct);

        return rows
            .GroupBy(r => r.MessageId)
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
