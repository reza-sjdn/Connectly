using Connectly.Application.Common.Dtos;
using Connectly.Application.Common.Exceptions;
using Connectly.Application.Common.Helpers;
using Connectly.Application.Common.Interfaces;
using Connectly.Domain.Entities.Reactions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Connectly.Application.Groups.Commands.SetGroupMessageReaction;

public class SetGroupMessageReactionCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, IRealtimeNotifier realtime)
    : IRequestHandler<SetGroupMessageReactionCommand, IReadOnlyList<ReactionSummaryDto>>
{
    public async Task<IReadOnlyList<ReactionSummaryDto>> Handle(SetGroupMessageReactionCommand request, CancellationToken ct)
    {
        var me = currentUser.UserId ?? throw new AppUnauthorizedException();
        await GroupMessageReactionProjection.RequireMessageAsync(db, request.GroupId, request.MessageId, me, ct);

        // A user has one reaction per message: switch the existing one in place, insert only when there is none.
        var updated = await db.GroupMessageReactions
            .Where(r => r.GroupMessageId == request.MessageId && r.UserId == me)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Type, request.Type), ct);

        if (updated == 0)
        {
            db.GroupMessageReactions.Add(new GroupMessageReaction { GroupMessageId = request.MessageId, UserId = me, Type = request.Type });
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateException)
            {
                // Two fast clicks inserted at the same moment: the other request won, so just switch the type.
                await db.GroupMessageReactions
                    .Where(r => r.GroupMessageId == request.MessageId && r.UserId == me)
                    .ExecuteUpdateAsync(s => s.SetProperty(r => r.Type, request.Type), ct);
            }
        }

        var summaries = await GroupMessageReactionProjection.SummaryAsync(db, request.MessageId, me, ct);
        var members = await GroupMessageReactionProjection.MemberIdsAsync(db, request.GroupId, ct);
        await realtime.GroupMessageReactionsChangedAsync(members, summaries.ToChange(request.MessageId, me, request.Type), ct);
        return summaries;
    }
}
