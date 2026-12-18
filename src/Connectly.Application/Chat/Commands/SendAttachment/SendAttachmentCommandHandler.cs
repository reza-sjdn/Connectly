using Connectly.Application.Chat.Dtos;
using Connectly.Application.Common.Exceptions;
using Connectly.Application.Common.Helpers;
using Connectly.Application.Common.Interfaces;
using Connectly.Domain.Entities.Chats;
using Connectly.Domain.Entities.Chats.Enums;
using Connectly.Domain.Entities.UserProfiles;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Connectly.Application.Chat.Commands.SendAttachment;

public class SendAttachmentCommandHandler(
    IApplicationDbContext db, ICurrentUser currentUser, IRealtimeNotifier realtime, IFileStorage storage, TimeProvider clock)
    : IRequestHandler<SendAttachmentCommand, MessageDto>
{
    public async Task<MessageDto> Handle(SendAttachmentCommand request, CancellationToken ct)
    {
        var me = currentUser.UserId ?? throw new AppUnauthorizedException();

        if (me == request.RecipientId)
            throw new ValidationException([new ValidationFailure("RecipientId", "You cannot message yourself.")]);

        if (!await db.UserProfiles.AnyAsync(p => p.Id == request.RecipientId, ct))
            throw new NotFoundException(nameof(UserProfile), request.RecipientId);

        // Reply target: checked before any bytes are written (a message of this conversation that I can still see).
        if (request.ReplyToMessageId is { } replyId)
        {
            var (first, second) = ChatPair.Order(me, request.RecipientId);
            var existingId = await db.Conversations
                .Where(c => c.UserAId == first && c.UserBId == second)
                .Select(c => (Guid?)c.Id)
                .FirstOrDefaultAsync(ct);
            await ReplyPreviews.RequirePrivateTargetAsync(db, existingId, replyId, me, ct);
        }

        // Only after the cheap checks: the bytes are written to private storage here.
        var stored = await ChatAttachmentFile.StoreAsync(request, "chat", storage, ct);

        try
        {
            var (a, b) = ChatPair.Order(me, request.RecipientId);
            var now = clock.GetUtcNow().UtcDateTime;

            var conversation = await db.Conversations.FirstOrDefaultAsync(c => c.UserAId == a && c.UserBId == b, ct);
            if (conversation is null)
            {
                conversation = new Conversation { UserAId = a, UserBId = b, CreatedAtUtc = now };
                db.Conversations.Add(conversation);
            }
            conversation.LastMessageAtUtc = now;

            var message = new Message
            {
                ConversationId = conversation.Id,
                SenderId = me,
                Content = stored.Kind == MessageKind.Voice ? string.Empty : (request.Caption ?? string.Empty).Trim(),   // voice messages have no caption
                CreatedAtUtc = now,
                ReplyToMessageId = request.ReplyToMessageId,
                Kind = stored.Kind,
                AttachmentKey = stored.Key,
                AttachmentFileName = stored.FileName,
                AttachmentContentType = stored.ContentType,
                AttachmentSize = stored.Size,
                AttachmentWidth = stored.Width,
                AttachmentHeight = stored.Height,
                AttachmentDurationSeconds = stored.DurationSeconds,
                AttachmentWaveform = stored.Waveform
            };
            db.Messages.Add(message);
            await db.SaveChangesAsync(ct);

            var dto = new MessageDto(message.Id, conversation.Id, me, request.RecipientId, message.Content, now, null)
            {
                Attachment = stored.ToDto()
            };
            if (request.ReplyToMessageId is { } quoted)
                dto = dto with { ReplyTo = (await ReplyPreviews.ForPrivateAsync(db, conversation.Id, [quoted], me, ct))[quoted] };

            await realtime.MessageReceivedAsync([me, request.RecipientId], dto, ct);
            return dto;
        }
        catch
        {
            // No message row was written, so do not leave an orphan file behind.
            await storage.DeletePrivateAsync(stored.Key, CancellationToken.None);
            throw;
        }
    }
}
