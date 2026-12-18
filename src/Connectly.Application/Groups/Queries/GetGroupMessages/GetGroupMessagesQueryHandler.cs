using Connectly.Application.Common.Dtos;
using Connectly.Application.Common.Exceptions;
using Connectly.Application.Common.Helpers;
using Connectly.Application.Common.Interfaces;
using Connectly.Application.Groups.Models;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Connectly.Application.Groups.Queries.GetGroupMessages;

public class GetGroupMessagesQueryHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<GetGroupMessagesQuery, CursorPage<GroupMessageDto>>
{
    public async Task<CursorPage<GroupMessageDto>> Handle(GetGroupMessagesQuery request, CancellationToken ct)
    {
        var me = currentUser.UserId ?? throw new AppUnauthorizedException();
        await GroupAccess.RequireMemberAsync(db, request.GroupId, me, ct);

        var query = db.GroupMessages.AsNoTracking().Where(m => m.GroupId == request.GroupId);
        if (PageCursor.TryDecode(request.Cursor, out var at, out var id))
            query = query.Where(m => m.CreatedAtUtc < at || (m.CreatedAtUtc == at && m.Id.CompareTo(id) < 0));

        var rows = await query
            .OrderByDescending(m => m.CreatedAtUtc).ThenByDescending(m => m.Id)
            .Take(request.PageSize + 1)
            .Select(m => new
            {
                Dto = new GroupMessageDto(m.Id, m.GroupId,
                    new AuthorDto(m.Sender.Id, m.Sender.FirstName, m.Sender.LastName, m.Sender.AvatarUrl),
                    m.Content, m.CreatedAtUtc)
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

        var reactions = await GroupMessageReactionProjection.SummariesAsync(db, items.Select(m => m.Id).ToList(), me, ct);
        var quotes = await ReplyPreviews.ForGroupAsync(db, request.GroupId,
            page.Where(r => r.ReplyId.HasValue).Select(r => r.ReplyId!.Value).Distinct().ToList(), ct);

        var withReactions = page
            .Select(r =>
            {
                var m = r.Dto;
                if (r.ReplyId is { } quoted) m = m with { ReplyTo = quotes[quoted] };
                return reactions.TryGetValue(m.Id, out var chips) ? m with { Reactions = chips } : m;
            })
            .ToList();

        return new CursorPage<GroupMessageDto>(withReactions, hasMore ? PageCursor.Encode(items[^1].CreatedAtUtc, items[^1].Id) : null);
    }
}
