using Connectly.Application.Common.Dtos;
using Connectly.Application.Common.Exceptions;
using Connectly.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Connectly.Application.Chat.Queries.GetMessageReactions;

public class GetMessageReactionsQueryHandler(IApplicationDbContext db, ICurrentUser currentUser)
    : IRequestHandler<GetMessageReactionsQuery, IReadOnlyList<ReactionDetailDto>>
{
    public async Task<IReadOnlyList<ReactionDetailDto>> Handle(GetMessageReactionsQuery request, CancellationToken ct)
    {
        var me = currentUser.UserId ?? throw new AppUnauthorizedException();
        await MessageReactionProjection.RequireParticipantsAsync(db, request.MessageId, me, ct);

        return await db.MessageReactions.AsNoTracking()
            .Where(r => r.MessageId == request.MessageId)
            .OrderBy(r => r.CreatedAtUtc)
            .Select(r => new ReactionDetailDto(
                new AuthorDto(r.User.Id, r.User.FirstName, r.User.LastName, r.User.AvatarUrl), r.Type))
            .ToListAsync(ct);
    }
}
