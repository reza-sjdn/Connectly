using Connectly.Application.Common.Dtos;
using Connectly.Application.Common.Exceptions;
using Connectly.Application.Common.Interfaces;
using Connectly.Domain.Entities.Groups;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Connectly.Application.Groups.Queries.GetGroupMessageAttachment;

public class GetGroupMessageAttachmentQueryHandler(IApplicationDbContext db, ICurrentUser currentUser, IFileStorage storage)
    : IRequestHandler<GetGroupMessageAttachmentQuery, AttachmentContent>
{
    public async Task<AttachmentContent> Handle(GetGroupMessageAttachmentQuery request, CancellationToken ct)
    {
        var me = currentUser.UserId ?? throw new AppUnauthorizedException();
        await GroupAccess.RequireMemberAsync(db, request.GroupId, me, ct);   // active members only (403 otherwise)

        // The message must belong to THIS group, so a member of group A cannot read files of group B by id.
        var row = await db.GroupMessages.AsNoTracking()
            .Where(m => m.Id == request.MessageId && m.GroupId == request.GroupId && m.AttachmentKey != null)
            .Select(m => new { m.Kind, m.AttachmentKey, m.AttachmentFileName, m.AttachmentContentType })
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException(nameof(GroupMessage), request.MessageId);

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
