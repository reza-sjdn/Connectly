using Connectly.Application.Common.Dtos;
using Connectly.Application.Common.Exceptions;
using Connectly.Application.Common.Helpers;
using Connectly.Application.Common.Interfaces;
using Connectly.Domain.Entities.Reactions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Connectly.Application.Chat.Commands.SetMessageReaction;

public class SetMessageReactionCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, IRealtimeNotifier realtime)
    : IRequestHandler<SetMessageReactionCommand, IReadOnlyList<ReactionSummaryDto>>
{
    public async Task<IReadOnlyList<ReactionSummaryDto>> Handle(SetMessageReactionCommand request, CancellationToken ct)
    {
        var me = currentUser.UserId ?? throw new AppUnauthorizedException();
        var participants = await MessageReactionProjection.RequireParticipantsAsync(db, request.MessageId, me, ct);

        // A user has one reaction per message: switch the existing one in place, insert only when there is none.
        var updated = await db.MessageReactions
            .Where(r => r.MessageId == request.MessageId && r.UserId == me)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Type, request.Type), ct);

        if (updated == 0)
        {
            db.MessageReactions.Add(new MessageReaction { MessageId = request.MessageId, UserId = me, Type = request.Type });
            try { await db.SaveChangesAsync(ct); }
            catch (DbUpdateException)
            {
                // Two fast clicks inserted at the same moment: the other request won, so just switch the type.
                await db.MessageReactions
                    .Where(r => r.MessageId == request.MessageId && r.UserId == me)
                    .ExecuteUpdateAsync(s => s.SetProperty(r => r.Type, request.Type), ct);
            }
        }

        var summaries = await MessageReactionProjection.SummaryAsync(db, request.MessageId, me, ct);
        await realtime.MessageReactionsChangedAsync(participants, summaries.ToChange(request.MessageId, me, request.Type), ct);
        return summaries;
    }
}
