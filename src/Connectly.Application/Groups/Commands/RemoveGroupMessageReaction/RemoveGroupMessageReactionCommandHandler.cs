using Connectly.Application.Common.Dtos;
using Connectly.Application.Common.Exceptions;
using Connectly.Application.Common.Helpers;
using Connectly.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Connectly.Application.Groups.Commands.RemoveGroupMessageReaction;

public class RemoveGroupMessageReactionCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, IRealtimeNotifier realtime)
    : IRequestHandler<RemoveGroupMessageReactionCommand, IReadOnlyList<ReactionSummaryDto>>
{
    public async Task<IReadOnlyList<ReactionSummaryDto>> Handle(RemoveGroupMessageReactionCommand request, CancellationToken ct)
    {
        var me = currentUser.UserId ?? throw new AppUnauthorizedException();
        await GroupMessageReactionProjection.RequireMessageAsync(db, request.GroupId, request.MessageId, me, ct);

        await db.GroupMessageReactions
            .Where(r => r.GroupMessageId == request.MessageId && r.UserId == me)
            .ExecuteDeleteAsync(ct);

        var summaries = await GroupMessageReactionProjection.SummaryAsync(db, request.MessageId, me, ct);
        var members = await GroupMessageReactionProjection.MemberIdsAsync(db, request.GroupId, ct);
        await realtime.GroupMessageReactionsChangedAsync(members, summaries.ToChange(request.MessageId, me, null), ct);
        return summaries;
    }
}
