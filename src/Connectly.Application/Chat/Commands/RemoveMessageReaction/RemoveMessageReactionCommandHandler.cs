using Connectly.Application.Common.Dtos;
using Connectly.Application.Common.Exceptions;
using Connectly.Application.Common.Helpers;
using Connectly.Application.Common.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Connectly.Application.Chat.Commands.RemoveMessageReaction;

public class RemoveMessageReactionCommandHandler(IApplicationDbContext db, ICurrentUser currentUser, IRealtimeNotifier realtime)
    : IRequestHandler<RemoveMessageReactionCommand, IReadOnlyList<ReactionSummaryDto>>
{
    public async Task<IReadOnlyList<ReactionSummaryDto>> Handle(RemoveMessageReactionCommand request, CancellationToken ct)
    {
        var me = currentUser.UserId ?? throw new AppUnauthorizedException();
        var participants = await MessageReactionProjection.RequireParticipantsAsync(db, request.MessageId, me, ct);

        await db.MessageReactions
            .Where(r => r.MessageId == request.MessageId && r.UserId == me)
            .ExecuteDeleteAsync(ct);

        var summaries = await MessageReactionProjection.SummaryAsync(db, request.MessageId, me, ct);
        await realtime.MessageReactionsChangedAsync(participants, summaries.ToChange(request.MessageId, me, null), ct);
        return summaries;
    }
}
