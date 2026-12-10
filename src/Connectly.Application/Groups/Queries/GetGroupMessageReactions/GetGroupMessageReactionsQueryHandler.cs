using Connectly.Application.Common.Dtos;
using Connectly.Application.Common.Exceptions;
using Connectly.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Connectly.Application.Groups.Queries.GetGroupMessageReactions;

public class GetGroupMessageReactionsQueryHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<GetGroupMessageReactionsQuery, IReadOnlyList<ReactionDetailDto>>
{
    public async Task<IReadOnlyList<ReactionDetailDto>> Handle(GetGroupMessageReactionsQuery request, CancellationToken ct)
    {
        var me = currentUser.UserId ?? throw new AppUnauthorizedException();
        await GroupMessageReactionProjection.RequireMessageAsync(db, request.GroupId, request.MessageId, me, ct);

        return await db.GroupMessageReactions.AsNoTracking()
            .Where(r => r.GroupMessageId == request.MessageId)
            .OrderBy(r => r.CreatedAtUtc)
            .Select(r => new ReactionDetailDto(
                new AuthorDto(r.User.Id, r.User.FirstName, r.User.LastName, r.User.AvatarUrl), r.Type))
            .ToListAsync(ct);
    }
}
