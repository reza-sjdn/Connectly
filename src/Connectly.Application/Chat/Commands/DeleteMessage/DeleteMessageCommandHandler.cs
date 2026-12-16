using Connectly.Application.Chat.Dtos;
using Connectly.Application.Common.Exceptions;
using Connectly.Application.Common.Interfaces;
using Connectly.Domain.Entities.Chats;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Connectly.Application.Chat.Commands.DeleteMessage;

public class DeleteMessageCommandHandler(
    IApplicationDbContext db, ICurrentUser currentUser, IRealtimeNotifier realtime, IFileStorage storage)
    : IRequestHandler<DeleteMessageCommand>
{
    public async Task Handle(DeleteMessageCommand request, CancellationToken ct)
    {
        var me = currentUser.UserId ?? throw new AppUnauthorizedException();

        var message = await db.Messages.Include(m => m.Conversation)
            .FirstOrDefaultAsync(m => m.Id == request.MessageId
                                      && (m.Conversation.UserAId == me || m.Conversation.UserBId == me), ct)
            ?? throw new NotFoundException(nameof(Message), request.MessageId);

        var iAmSender = message.SenderId == me;
        if (request.ForEveryone && !iAmSender)
            throw new ForbiddenException("You can only delete your own messages for everyone.");

        var conversation = message.Conversation;
        var removeRow = request.ForEveryone;

        if (!request.ForEveryone)
        {
            if (iAmSender) message.HiddenForSender = true; else message.HiddenForRecipient = true;
            // Hidden by both people: nobody can see it any more, so free the row and the file.
            removeRow = message.HiddenForSender && message.HiddenForRecipient;
        }

        if (removeRow)
        {
            // The conversation list orders by the newest message: fall back to the previous one (or the creation time).
            var previous = await db.Messages
                .Where(m => m.ConversationId == conversation.Id && m.Id != message.Id)
                .MaxAsync(m => (DateTime?)m.CreatedAtUtc, ct);
            conversation.LastMessageAtUtc = previous ?? conversation.CreatedAtUtc;

            db.Messages.Remove(message);   // reactions are removed by the database (cascade)
        }

        await db.SaveChangesAsync(ct);

        if (removeRow && message.AttachmentKey is { } key)
        {
            // Only after the row is gone. A file that could not be removed is an orphan, never a failed request.
            try { await storage.DeletePrivateAsync(key, CancellationToken.None); }
            catch { /* ignore */ }
        }

        var dto = new MessageDeletedDto(message.Id, conversation.Id);
        // "Delete for me" only matters to my own tabs; "delete for everyone" updates both people.
        Guid[] audience = request.ForEveryone ? new[] { conversation.UserAId, conversation.UserBId } : new[] { me };
        await realtime.MessageDeletedAsync(audience, dto, ct);
    }
}
