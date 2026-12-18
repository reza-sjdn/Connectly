using Connectly.Application.Chat.Dtos;
using Connectly.Application.Common.Dtos;
using Connectly.Application.Common.Exceptions;
using Connectly.Application.Common.Helpers;
using Connectly.Application.Common.Interfaces;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Connectly.Application.Chat.Queries.GetMessagesWith;

public class GetMessagesWithQueryHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<GetMessagesWithQuery, CursorPage<MessageDto>>
{
    public async Task<CursorPage<MessageDto>> Handle(GetMessagesWithQuery request, CancellationToken ct)
    {
        var me = currentUser.UserId ?? throw new AppUnauthorizedException();
        var other = request.UserId;
        var (a, b) = ChatPair.Order(me, other);

        var conversationId = await db.Conversations
            .Where(c => c.UserAId == a && c.UserBId == b)
            .Select(c => (Guid?)c.Id)
            .FirstOrDefaultAsync(ct);
        if (conversationId is null) return new CursorPage<MessageDto>([], null);

        var query = db.Messages.AsNoTracking()
            .Where(m => m.ConversationId == conversationId
                        && (m.SenderId == me ? !m.HiddenForSender : !m.HiddenForRecipient));   // "delete for me" hides it
        if (PageCursor.TryDecode(request.Cursor, out var at, out var id))
            query = query.Where(m => m.CreatedAtUtc < at || (m.CreatedAtUtc == at && m.Id.CompareTo(id) < 0));

        var rows = await query
            .OrderByDescending(m => m.CreatedAtUtc).ThenByDescending(m => m.Id)
            .Take(request.PageSize + 1)
            .Select(m => new
            {
                Dto = new MessageDto(m.Id, m.ConversationId, m.SenderId,
                    m.SenderId == me ? other : me, m.Content, m.CreatedAtUtc, m.ReadAtUtc)
                {
                    EditedAtUtc = m.EditedAtUtc,
                    Attachment = ChatAttachmentMapping.ToDto(m.AttachmentKey, m.Kind, m.AttachmentFileName,
                        m.AttachmentContentType, m.AttachmentSize, m.AttachmentWidth, m.AttachmentHeight,
                        m.AttachmentDurationSeconds, m.AttachmentWaveform)
                },
                ReplyId = m.ReplyToMessageId
            })
            .ToListAsync(ct);

        var hasMore = rows.Count > request.PageSize;
        var page = hasMore ? rows.Take(request.PageSize).ToList() : rows;
        var items = page.Select(r => r.Dto).ToList();

        var reactions = await MessageReactionProjection.SummariesAsync(db, items.Select(m => m.Id).ToList(), me, ct);
        var quotes = await ReplyPreviews.ForPrivateAsync(db, conversationId.Value,
            page.Where(r => r.ReplyId.HasValue).Select(r => r.ReplyId!.Value).Distinct().ToList(), me, ct);

        var withReactions = page
            .Select(r =>
            {
                var m = r.Dto;
                if (r.ReplyId is { } quoted) m = m with { ReplyTo = quotes[quoted] };
                return reactions.TryGetValue(m.Id, out var chips) ? m with { Reactions = chips } : m;
            })
            .ToList();

        return new CursorPage<MessageDto>(withReactions, hasMore ? PageCursor.Encode(items[^1].CreatedAtUtc, items[^1].Id) : null);
    }
}
