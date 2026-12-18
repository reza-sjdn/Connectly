using Connectly.Api.Services;
using Connectly.Application.Common.Dtos;
using Connectly.Application.Common.Helpers;
using Connectly.Application.Groups.Commands.ChangeMemberRole;
using Connectly.Application.Groups.Commands.CreateGroup;
using Connectly.Application.Groups.Commands.JoinGroup;
using Connectly.Application.Groups.Commands.LeaveGroup;
using Connectly.Application.Groups.Commands.DeleteGroupMessage;
using Connectly.Application.Groups.Commands.EditGroupMessage;
using Connectly.Application.Groups.Commands.RemoveGroupMessageReaction;
using Connectly.Application.Groups.Commands.RemoveMember;
using Connectly.Application.Groups.Commands.ReviewJoinRequest;
using Connectly.Application.Groups.Commands.SendGroupAttachment;
using Connectly.Application.Groups.Commands.SendGroupMessage;
using Connectly.Application.Groups.Commands.SetGroupMessageReaction;
using Connectly.Application.Groups.Commands.UpdateGroup;
using Connectly.Application.Groups.Enums;
using Connectly.Application.Groups.Models;
using Connectly.Application.Groups.Queries.GetGroup;
using Connectly.Application.Groups.Queries.GetGroupMembers;
using Connectly.Application.Groups.Queries.GetGroupMessageAttachment;
using Connectly.Application.Groups.Queries.GetGroupMessageReactions;
using Connectly.Application.Groups.Queries.GetGroupMessages;
using Connectly.Application.Groups.Queries.GetGroupPosts;
using Connectly.Application.Groups.Queries.GetGroups;
using Connectly.Application.Groups.Queries.GetJoinRequests;
using Connectly.Application.Posts.Dtos;
using Connectly.Domain.Entities.Groups.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Connectly.Api.Controllers;

public record UpdateGroupRequest(string Name, string? Description, GroupPrivacy Privacy);
public record ChangeRoleRequest(GroupRole Role);
public record SendGroupMessageRequest(string Content, Guid? ReplyToMessageId = null);
public record EditGroupMessageRequest(string Content);

[ApiController]
[Authorize]
[Route("api/groups")]
public class GroupsController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<GroupSummaryDto>>> List([FromQuery] GroupListScope scope = GroupListScope.Mine, CancellationToken ct = default)
        => Ok(await sender.Send(new GetGroupsQuery(scope), ct));

    [HttpPost]
    public async Task<ActionResult<GroupDetailsDto>> Create(CreateGroupCommand command, CancellationToken ct)
        => Ok(await sender.Send(command, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<GroupDetailsDto>> Get(Guid id, CancellationToken ct)
        => Ok(await sender.Send(new GetGroupQuery(id), ct));

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<GroupDetailsDto>> Update(Guid id, UpdateGroupRequest body, CancellationToken ct)
        => Ok(await sender.Send(new UpdateGroupCommand(id, body.Name, body.Description, body.Privacy), ct));

    [HttpPost("{id:guid}/join")]
    public async Task<ActionResult<GroupDetailsDto>> Join(Guid id, CancellationToken ct)
        => Ok(await sender.Send(new JoinGroupCommand(id), ct));

    [HttpDelete("{id:guid}/membership")]
    public async Task<IActionResult> Leave(Guid id, CancellationToken ct)
    {
        await sender.Send(new LeaveGroupCommand(id), ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/members")]
    public async Task<ActionResult<PagedResult<GroupMemberDto>>> Members(
        Guid id, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default)
        => Ok(await sender.Send(new GetGroupMembersQuery(id, page, pageSize), ct));

    [HttpPut("{id:guid}/members/{userId:guid}/role")]
    public async Task<IActionResult> ChangeRole(Guid id, Guid userId, ChangeRoleRequest body, CancellationToken ct)
    {
        await sender.Send(new ChangeMemberRoleCommand(id, userId, body.Role), ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}/members/{userId:guid}")]
    public async Task<IActionResult> RemoveMember(Guid id, Guid userId, CancellationToken ct)
    {
        await sender.Send(new RemoveMemberCommand(id, userId), ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/requests")]
    public async Task<ActionResult<IReadOnlyList<JoinRequestDto>>> Requests(Guid id, CancellationToken ct)
        => Ok(await sender.Send(new GetJoinRequestsQuery(id), ct));

    [HttpPost("{id:guid}/requests/{userId:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, Guid userId, CancellationToken ct)
    {
        await sender.Send(new ReviewJoinRequestCommand(id, userId, true), ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}/requests/{userId:guid}")]
    public async Task<IActionResult> Reject(Guid id, Guid userId, CancellationToken ct)
    {
        await sender.Send(new ReviewJoinRequestCommand(id, userId, false), ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/posts")]
    public async Task<ActionResult<CursorPage<PostDto>>> Posts(
        Guid id, [FromQuery] string? cursor, [FromQuery] int pageSize = 10, CancellationToken ct = default)
        => Ok(await sender.Send(new GetGroupPostsQuery(id, cursor, pageSize), ct));

    // Newest first; the client reverses for display and passes nextCursor to load older messages.
    [HttpGet("{id:guid}/messages")]
    public async Task<ActionResult<CursorPage<GroupMessageDto>>> Messages(
        Guid id, [FromQuery] string? cursor, [FromQuery] int pageSize = 30, CancellationToken ct = default)
        => Ok(await sender.Send(new GetGroupMessagesQuery(id, cursor, pageSize), ct));

    [HttpPost("{id:guid}/messages")]
    public async Task<ActionResult<GroupMessageDto>> SendMessage(Guid id, SendGroupMessageRequest body, CancellationToken ct)
        => Ok(await sender.Send(new SendGroupMessageCommand(id, body.Content, body.ReplyToMessageId), ct));

    // multipart/form-data: "file" (required, max 50 MB) + optional "caption", "width"/"height" (images),
    // "durationSeconds" (songs) and "asFile" (send a photo or song as a plain file). Active members only.
    [HttpPost("{id:guid}/attachments")]
    [RequestSizeLimit(ChatAttachmentFile.RequestLimitBytes)]
    public async Task<ActionResult<GroupMessageDto>> SendAttachment(
        Guid id, IFormFile file, [FromForm] string? caption, [FromForm] int? width, [FromForm] int? height,
        [FromForm] int? durationSeconds, [FromForm] bool? asFile,
        [FromForm] bool? asVoice, [FromForm] string? waveform, [FromForm] Guid? replyToMessageId, CancellationToken ct)
    {
        var upload = new FileUpload(file.OpenReadStream(), file.FileName, file.ContentType, file.Length);
        return Ok(await sender.Send(
            new SendGroupAttachmentCommand(id, upload, caption, width, height, durationSeconds, asFile ?? false,
                asVoice ?? false, waveform, replyToMessageId), ct));
    }

    // Active members of that group only. ?download=true forces "Save as" (Content-Disposition: attachment).
    [HttpGet("{id:guid}/messages/{messageId:guid}/attachment")]
    public async Task<IActionResult> MessageAttachment(Guid id, Guid messageId, [FromQuery] bool download = false, CancellationToken ct = default)
        => AttachmentResponse.Create(Response, await sender.Send(new GetGroupMessageAttachmentQuery(id, messageId), ct), download);

    // Author only, within 48 hours (admins cannot rewrite other people's words).
    [HttpPut("{id:guid}/messages/{messageId:guid}")]
    public async Task<ActionResult<GroupMessageEditedDto>> EditMessage(
        Guid id, Guid messageId, EditGroupMessageRequest body, CancellationToken ct)
        => Ok(await sender.Send(new EditGroupMessageCommand(id, messageId, body.Content), ct));

    // The author, or a group admin (moderation). Removes it for every member.
    [HttpDelete("{id:guid}/messages/{messageId:guid}")]
    public async Task<IActionResult> DeleteMessage(Guid id, Guid messageId, CancellationToken ct)
    {
        await sender.Send(new DeleteGroupMessageCommand(id, messageId), ct);
        return NoContent();
    }

    // ---- reactions on a group chat message (members only) ----
    [HttpPut("{id:guid}/messages/{messageId:guid}/reaction")]
    public async Task<ActionResult<IReadOnlyList<ReactionSummaryDto>>> SetMessageReaction(
        Guid id, Guid messageId, SetReactionRequest body, CancellationToken ct)
        => Ok(await sender.Send(new SetGroupMessageReactionCommand(id, messageId, body.Type), ct));

    [HttpDelete("{id:guid}/messages/{messageId:guid}/reaction")]
    public async Task<ActionResult<IReadOnlyList<ReactionSummaryDto>>> RemoveMessageReaction(
        Guid id, Guid messageId, CancellationToken ct)
        => Ok(await sender.Send(new RemoveGroupMessageReactionCommand(id, messageId), ct));

    [HttpGet("{id:guid}/messages/{messageId:guid}/reactions")]
    public async Task<ActionResult<IReadOnlyList<ReactionDetailDto>>> MessageReactions(
        Guid id, Guid messageId, CancellationToken ct)
        => Ok(await sender.Send(new GetGroupMessageReactionsQuery(id, messageId), ct));
}
