using Connectly.Application.Common.Exceptions;
using Connectly.Application.Common.Helpers;
using Connectly.Application.Common.Interfaces;
using Connectly.Application.Groups.Models;
using Connectly.Domain.Entities.Groups;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Connectly.Application.Groups.Commands.EditGroupMessage;

public class EditGroupMessageCommandHandler(
    IApplicationDbContext db, ICurrentUser currentUser, IRealtimeNotifier realtime, TimeProvider clock)
    : IRequestHandler<EditGroupMessageCommand, GroupMessageEditedDto>
{
    public async Task<GroupMessageEditedDto> Handle(EditGroupMessageCommand request, CancellationToken ct)
    {
        var me = currentUser.UserId ?? throw new AppUnauthorizedException();
        await GroupAccess.RequireMemberAsync(db, request.GroupId, me, ct);

        var message = await db.GroupMessages
            .FirstOrDefaultAsync(m => m.Id == request.MessageId && m.GroupId == request.GroupId, ct)
            ?? throw new NotFoundException(nameof(GroupMessage), request.MessageId);

        // Even group admins can only edit their own words. They may delete anyone's message, not rewrite it.
        if (message.SenderId != me)
            throw new ForbiddenException("You can only edit your own messages.");

        var now = clock.GetUtcNow().UtcDateTime;
        MessageEditRules.EnsureEditable(message.Kind, message.CreatedAtUtc, now);
        var content = MessageEditRules.NormalizeContent(message.Kind, request.Content);

        if (content == message.Content)
            return new GroupMessageEditedDto(message.Id, message.GroupId, message.Content, message.EditedAtUtc);

        message.Content = content;
        message.EditedAtUtc = now;
        await db.SaveChangesAsync(ct);

        var dto = new GroupMessageEditedDto(message.Id, message.GroupId, message.Content, now);
        var memberIds = await GroupMessageReactionProjection.MemberIdsAsync(db, request.GroupId, ct);
        await realtime.GroupMessageEditedAsync(memberIds, dto, ct);
        return dto;
    }
}
