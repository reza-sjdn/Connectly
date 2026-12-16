using Connectly.Application.Chat.Dtos;
using Connectly.Application.Common.Exceptions;
using Connectly.Application.Common.Helpers;
using Connectly.Application.Common.Interfaces;
using Connectly.Domain.Entities.Chats;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Connectly.Application.Chat.Commands.EditMessage;

public class EditMessageCommandHandler(
    IApplicationDbContext db, ICurrentUser currentUser, IRealtimeNotifier realtime, TimeProvider clock)
    : IRequestHandler<EditMessageCommand, MessageEditedDto>
{
    public async Task<MessageEditedDto> Handle(EditMessageCommand request, CancellationToken ct)
    {
        var me = currentUser.UserId ?? throw new AppUnauthorizedException();

        // Participants only. Anyone else (and a message I deleted for myself) gets a 404.
        var message = await db.Messages.Include(m => m.Conversation)
            .FirstOrDefaultAsync(m => m.Id == request.MessageId
                                      && (m.Conversation.UserAId == me || m.Conversation.UserBId == me), ct);
        if (message is null || (message.SenderId == me ? message.HiddenForSender : message.HiddenForRecipient))
            throw new NotFoundException(nameof(Message), request.MessageId);

        if (message.SenderId != me)
            throw new ForbiddenException("You can only edit your own messages.");

        var now = clock.GetUtcNow().UtcDateTime;
        MessageEditRules.EnsureEditable(message.Kind, message.CreatedAtUtc, now);
        var content = MessageEditRules.NormalizeContent(message.Kind, request.Content);

        // Saving the same text again is not an edit (no "edited" label, no push).
        if (content == message.Content)
            return new MessageEditedDto(message.Id, message.ConversationId, message.Content, message.EditedAtUtc);

        message.Content = content;
        message.EditedAtUtc = now;
        await db.SaveChangesAsync(ct);

        var dto = new MessageEditedDto(message.Id, message.ConversationId, message.Content, now);
        await realtime.MessageEditedAsync([message.Conversation.UserAId, message.Conversation.UserBId], dto, ct);
        return dto;
    }
}
