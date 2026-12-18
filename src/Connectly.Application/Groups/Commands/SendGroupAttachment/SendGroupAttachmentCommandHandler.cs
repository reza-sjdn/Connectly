using Connectly.Application.Common.Dtos;
using Connectly.Application.Common.Exceptions;
using Connectly.Application.Common.Helpers;
using Connectly.Application.Common.Interfaces;
using Connectly.Application.Groups.Models;
using Connectly.Domain.Entities.Chats.Enums;
using Connectly.Domain.Entities.Groups;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Connectly.Application.Groups.Commands.SendGroupAttachment;

public class SendGroupAttachmentCommandHandler(
    IApplicationDbContext db, ICurrentUser currentUser, IRealtimeNotifier realtime, IFileStorage storage)
    : IRequestHandler<SendGroupAttachmentCommand, GroupMessageDto>
{
    public async Task<GroupMessageDto> Handle(SendGroupAttachmentCommand request, CancellationToken ct)
    {
        var me = currentUser.UserId ?? throw new AppUnauthorizedException();
        await GroupAccess.RequireMemberAsync(db, request.GroupId, me, ct);

        if (request.ReplyToMessageId is { } replyId)
            await ReplyPreviews.RequireGroupTargetAsync(db, request.GroupId, replyId, ct);

        var stored = await ChatAttachmentFile.StoreAsync(request, "group-chat", storage, ct);

        try
        {
            var message = new GroupMessage
            {
                GroupId = request.GroupId,
                SenderId = me,
                ReplyToMessageId = request.ReplyToMessageId,
                Content = stored.Kind == MessageKind.Voice ? string.Empty : (request.Caption ?? string.Empty).Trim(),   // voice messages have no caption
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
            db.GroupMessages.Add(message);
            await db.SaveChangesAsync(ct);

            var dto = await db.GroupMessages.AsNoTracking().Where(m => m.Id == message.Id)
                .Select(m => new GroupMessageDto(m.Id, m.GroupId,
                    new AuthorDto(m.Sender.Id, m.Sender.FirstName, m.Sender.LastName, m.Sender.AvatarUrl),
                    m.Content, m.CreatedAtUtc)
                {
                    Attachment = ChatAttachmentMapping.ToDto(m.AttachmentKey, m.Kind, m.AttachmentFileName,
                        m.AttachmentContentType, m.AttachmentSize, m.AttachmentWidth, m.AttachmentHeight,
                        m.AttachmentDurationSeconds, m.AttachmentWaveform)
                })
                .FirstAsync(ct);
            if (request.ReplyToMessageId is { } quoted)
                dto = dto with { ReplyTo = (await ReplyPreviews.ForGroupAsync(db, request.GroupId, [quoted], ct))[quoted] };

            var memberIds = await GroupMessageReactionProjection.MemberIdsAsync(db, request.GroupId, ct);
            await realtime.GroupMessageReceivedAsync(memberIds, dto, ct);   // sender's other tabs included
            return dto;
        }
        catch
        {
            await storage.DeletePrivateAsync(stored.Key, CancellationToken.None);
            throw;
        }
    }
}
