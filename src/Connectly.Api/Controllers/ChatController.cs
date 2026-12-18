using Connectly.Application.Chat.Commands.DeleteMessage;
using Connectly.Application.Chat.Commands.EditMessage;
using Connectly.Application.Chat.Commands.MarkConversationRead;
using Connectly.Application.Chat.Commands.RemoveMessageReaction;
using Connectly.Application.Chat.Commands.SendAttachment;
using Connectly.Application.Chat.Commands.SendMessage;
using Connectly.Application.Chat.Commands.SetMessageReaction;
using Connectly.Application.Chat.Dtos;
using Connectly.Application.Chat.Queries.GetConversations;
using Connectly.Application.Chat.Queries.GetMessageAttachment;
using Connectly.Application.Chat.Queries.GetMessageReactions;
using Connectly.Application.Chat.Queries.GetMessagesWith;
using Connectly.Application.Chat.Queries.GetUnreadMessageCount;
using Connectly.Api.Services;
using Connectly.Application.Common.Dtos;
using Connectly.Application.Common.Helpers;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Connectly.Api.Controllers;

public record SendMessageRequest(string Content, Guid? ReplyToMessageId = null);
public record EditMessageRequest(string Content);

[ApiController]
[Authorize]
[Route("api/chat")]
public class ChatController(ISender sender) : ControllerBase
{
    [HttpGet("conversations")]
    public async Task<ActionResult<IReadOnlyList<ConversationDto>>> Conversations(CancellationToken ct)
        => Ok(await sender.Send(new GetConversationsQuery(), ct));

    [HttpGet("unread-count")]
    public async Task<IActionResult> UnreadCount(CancellationToken ct)
        => Ok(new { count = await sender.Send(new GetUnreadMessageCountQuery(), ct) });

    // Newest first; the client reverses for display and passes nextCursor to load older messages.
    [HttpGet("with/{userId:guid}/messages")]
    public async Task<ActionResult<CursorPage<MessageDto>>> Messages(
        Guid userId, [FromQuery] string? cursor, [FromQuery] int pageSize = 30, CancellationToken ct = default)
        => Ok(await sender.Send(new GetMessagesWithQuery(userId, cursor, pageSize), ct));

    [HttpPost("with/{userId:guid}/messages")]
    public async Task<ActionResult<MessageDto>> Send(Guid userId, SendMessageRequest body, CancellationToken ct)
        => Ok(await sender.Send(new SendMessageCommand(userId, body.Content, body.ReplyToMessageId), ct));

    // multipart/form-data: "file" (required, max 50 MB) + optional "caption", "width"/"height" (images),
    // "durationSeconds" (songs, voice) and "asFile" (send a photo or song as a plain file);
    // a voice message sends "asVoice"=true, "durationSeconds" and an optional "waveform" (base64, up to 128 bytes);
    // any of them can be a reply: "replyToMessageId" = id of a message of this conversation
    [HttpPost("with/{userId:guid}/attachments")]
    [RequestSizeLimit(ChatAttachmentFile.RequestLimitBytes)]
    public async Task<ActionResult<MessageDto>> SendAttachment(
        Guid userId, IFormFile file, [FromForm] string? caption, [FromForm] int? width, [FromForm] int? height,
        [FromForm] int? durationSeconds, [FromForm] bool? asFile,
        [FromForm] bool? asVoice, [FromForm] string? waveform, [FromForm] Guid? replyToMessageId, CancellationToken ct)
    {
        var upload = new FileUpload(file.OpenReadStream(), file.FileName, file.ContentType, file.Length);
        return Ok(await sender.Send(
            new SendAttachmentCommand(userId, upload, caption, width, height, durationSeconds, asFile ?? false,
                asVoice ?? false, waveform, replyToMessageId), ct));
    }

    // Participants only. ?download=true forces "Save as" (Content-Disposition: attachment).
    [HttpGet("messages/{messageId:guid}/attachment")]
    public async Task<IActionResult> Attachment(Guid messageId, [FromQuery] bool download = false, CancellationToken ct = default)
        => AttachmentResponse.Create(Response, await sender.Send(new GetMessageAttachmentQuery(messageId), ct), download);

    // Sender only, within 48 hours. Text messages keep some text; a photo/file/song caption may be cleared. Voice: not editable.
    [HttpPut("messages/{messageId:guid}")]
    public async Task<ActionResult<MessageEditedDto>> Edit(Guid messageId, EditMessageRequest body, CancellationToken ct)
        => Ok(await sender.Send(new EditMessageCommand(messageId, body.Content), ct));

    // forEveryone=false (default): "delete for me", hides it only for me (either participant).
    // forEveryone=true: removes it for both people (sender only), including the stored file and reactions.
    [HttpDelete("messages/{messageId:guid}")]
    public async Task<IActionResult> Delete(Guid messageId, [FromQuery] bool forEveryone = false, CancellationToken ct = default)
    {
        await sender.Send(new DeleteMessageCommand(messageId, forEveryone), ct);
        return NoContent();
    }

    // ---- reactions on a private message (participants only) ----
    [HttpPut("messages/{messageId:guid}/reaction")]
    public async Task<ActionResult<IReadOnlyList<ReactionSummaryDto>>> SetReaction(
        Guid messageId, SetReactionRequest body, CancellationToken ct)
        => Ok(await sender.Send(new SetMessageReactionCommand(messageId, body.Type), ct));

    [HttpDelete("messages/{messageId:guid}/reaction")]
    public async Task<ActionResult<IReadOnlyList<ReactionSummaryDto>>> RemoveReaction(Guid messageId, CancellationToken ct)
        => Ok(await sender.Send(new RemoveMessageReactionCommand(messageId), ct));

    [HttpGet("messages/{messageId:guid}/reactions")]
    public async Task<ActionResult<IReadOnlyList<ReactionDetailDto>>> Reactions(Guid messageId, CancellationToken ct)
        => Ok(await sender.Send(new GetMessageReactionsQuery(messageId), ct));

    [HttpPost("with/{userId:guid}/read")]
    public async Task<IActionResult> MarkRead(Guid userId, CancellationToken ct)
    {
        await sender.Send(new MarkConversationReadCommand(userId), ct);
        return NoContent();
    }
}
