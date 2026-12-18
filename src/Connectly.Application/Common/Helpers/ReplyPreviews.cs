using Connectly.Application.Common.Dtos;
using Connectly.Application.Common.Interfaces;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.EntityFrameworkCore;

namespace Connectly.Application.Common.Helpers;

/// <summary>
/// Everything "reply to a message" needs, shared by private chat and group chat:
/// checking that the message being replied to is a legal target, and building the quoted preview.
/// </summary>
public static class ReplyPreviews
{
    public const int MaxTextLength = 120;

    private const string Gone = "The message you are replying to no longer exists.";

    /// <summary>Shortened one-line text for the quote. Null when there is nothing to show.</summary>
    public static string? Snippet(string? content)
    {
        if (string.IsNullOrWhiteSpace(content)) return null;
        var text = string.Join(' ', content.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));   // one line
        return text.Length > MaxTextLength ? text[..MaxTextLength] + "…" : text;
    }

    public static ReplyPreviewDto Deleted(Guid id) => new(id, true);

    // ------------------------------------------------------------------ private chat

    /// <summary>The target must be a message of THIS conversation that I can still see (not "deleted for me").</summary>
    public static async Task RequirePrivateTargetAsync(
        IApplicationDbContext db, Guid? conversationId, Guid replyToId, Guid me, CancellationToken ct)
    {
        var ok = conversationId is { } cid && await db.Messages.AnyAsync(
            m => m.Id == replyToId && m.ConversationId == cid
                 && (m.SenderId == me ? !m.HiddenForSender : !m.HiddenForRecipient), ct);
        if (!ok) throw new ValidationException([new ValidationFailure("ReplyToMessageId", Gone)]);
    }

    /// <summary>Quotes for many messages with two queries. Every requested id is in the result (missing ones are "deleted").</summary>
    public static async Task<Dictionary<Guid, ReplyPreviewDto>> ForPrivateAsync(
        IApplicationDbContext db, Guid conversationId, IReadOnlyCollection<Guid> ids, Guid me, CancellationToken ct)
    {
        var result = new Dictionary<Guid, ReplyPreviewDto>();
        if (ids.Count == 0) return result;
        var wanted = ids.ToList();

        var rows = await db.Messages.AsNoTracking()
            .Where(m => wanted.Contains(m.Id) && m.ConversationId == conversationId
                        && (m.SenderId == me ? !m.HiddenForSender : !m.HiddenForRecipient))
            .Select(m => new { m.Id, m.SenderId, m.Content, m.Kind, m.AttachmentFileName, m.AttachmentDurationSeconds })
            .ToListAsync(ct);

        var senderIds = rows.Select(r => r.SenderId).Distinct().ToList();
        var names = (await db.UserProfiles.AsNoTracking()
                .Where(p => senderIds.Contains(p.Id))
                .Select(p => new { p.Id, p.FirstName, p.LastName })
                .ToListAsync(ct))
            .ToDictionary(p => p.Id, p => $"{p.FirstName} {p.LastName}".Trim());

        foreach (var r in rows)
            result[r.Id] = new ReplyPreviewDto(r.Id, false, r.SenderId, names.GetValueOrDefault(r.SenderId),
                r.Kind, Snippet(r.Content), r.AttachmentFileName, r.AttachmentDurationSeconds);

        foreach (var id in wanted) result.TryAdd(id, Deleted(id));
        return result;
    }

    // ------------------------------------------------------------------ group chat

    /// <summary>The target must be a message of THIS group (the caller has already checked that I am a member).</summary>
    public static async Task RequireGroupTargetAsync(
        IApplicationDbContext db, Guid groupId, Guid replyToId, CancellationToken ct)
    {
        if (!await db.GroupMessages.AnyAsync(m => m.Id == replyToId && m.GroupId == groupId, ct))
            throw new ValidationException([new ValidationFailure("ReplyToMessageId", Gone)]);
    }

    public static async Task<Dictionary<Guid, ReplyPreviewDto>> ForGroupAsync(
        IApplicationDbContext db, Guid groupId, IReadOnlyCollection<Guid> ids, CancellationToken ct)
    {
        var result = new Dictionary<Guid, ReplyPreviewDto>();
        if (ids.Count == 0) return result;
        var wanted = ids.ToList();

        var rows = await db.GroupMessages.AsNoTracking()
            .Where(m => wanted.Contains(m.Id) && m.GroupId == groupId)
            .Select(m => new
            {
                m.Id, m.SenderId, m.Sender.FirstName, m.Sender.LastName,
                m.Content, m.Kind, m.AttachmentFileName, m.AttachmentDurationSeconds
            })
            .ToListAsync(ct);

        foreach (var r in rows)
            result[r.Id] = new ReplyPreviewDto(r.Id, false, r.SenderId, $"{r.FirstName} {r.LastName}".Trim(),
                r.Kind, Snippet(r.Content), r.AttachmentFileName, r.AttachmentDurationSeconds);

        foreach (var id in wanted) result.TryAdd(id, Deleted(id));
        return result;
    }
}
