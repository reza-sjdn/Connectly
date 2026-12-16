using Connectly.Application.Common.Exceptions;
using Connectly.Application.Common.Interfaces;
using Connectly.Application.Groups.Models;
using Connectly.Domain.Entities.Groups;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Connectly.Application.Groups.Commands.DeleteGroupMessage;

public class DeleteGroupMessageCommandHandler(
    IApplicationDbContext db, ICurrentUser currentUser, IRealtimeNotifier realtime, IFileStorage storage)
    : IRequestHandler<DeleteGroupMessageCommand>
{
    public async Task Handle(DeleteGroupMessageCommand request, CancellationToken ct)
    {
        var me = currentUser.UserId ?? throw new AppUnauthorizedException();
        await GroupAccess.RequireMemberAsync(db, request.GroupId, me, ct);

        var message = await db.GroupMessages
            .FirstOrDefaultAsync(m => m.Id == request.MessageId && m.GroupId == request.GroupId, ct)
            ?? throw new NotFoundException(nameof(GroupMessage), request.MessageId);

        // The author can delete their own message; group admins can delete anyone's (moderation).
        if (message.SenderId != me)
            await GroupAccess.RequireAdminAsync(db, request.GroupId, me, ct);

        var attachmentKey = message.AttachmentKey;
        db.GroupMessages.Remove(message);   // reactions are removed by the database (cascade)
        await db.SaveChangesAsync(ct);

        if (attachmentKey is not null)
        {
            try { await storage.DeletePrivateAsync(attachmentKey, CancellationToken.None); }
            catch { /* an orphan file is harmless, never fail the delete */ }
        }

        var memberIds = await GroupMessageReactionProjection.MemberIdsAsync(db, request.GroupId, ct);
        await realtime.GroupMessageDeletedAsync(memberIds, new GroupMessageDeletedDto(request.MessageId, request.GroupId), ct);
    }
}
