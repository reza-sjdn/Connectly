using Connectly.Application.Common.Dtos;
using Connectly.Application.Common.Exceptions;
using Connectly.Application.Common.Interfaces;
using Connectly.Domain.Entities.Chats;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Connectly.Application.Chat.Queries.GetMessageAttachment;

public class GetMessageAttachmentQueryHandler(IApplicationDbContext db, ICurrentUser currentUser, IFileStorage storage)
    : IRequestHandler<GetMessageAttachmentQuery, AttachmentContent>
{
    public async Task<AttachmentContent> Handle(GetMessageAttachmentQuery request, CancellationToken ct)
    {
        var me = currentUser.UserId ?? throw new AppUnauthorizedException();

        // Only the two participants can read it. Anyone else gets a 404, so message ids cannot be probed.
        var row = await db.Messages.AsNoTracking()
            .Where(m => m.Id == request.MessageId && m.AttachmentKey != null
                        && (m.Conversation.UserAId == me || m.Conversation.UserBId == me))
            .Select(m => new { m.Kind, m.AttachmentKey, m.AttachmentFileName, m.AttachmentContentType })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException(nameof(Message), request.MessageId);

        try
        {
            return new AttachmentContent(
                storage.OpenPrivateRead(row.AttachmentKey!),
                row.AttachmentContentType ?? "application/octet-stream",
                row.AttachmentFileName ?? "file",
                row.Kind);
        }
        catch (FileNotFoundException)
        {
            throw new NotFoundException("Attachment file", request.MessageId);
        }
    }
}
