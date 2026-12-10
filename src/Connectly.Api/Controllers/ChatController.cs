using Connectly.Application.Chat.Commands.MarkConversationRead;
using Connectly.Application.Chat.Commands.RemoveMessageReaction;
using Connectly.Application.Chat.Commands.SendMessage;
using Connectly.Application.Chat.Commands.SetMessageReaction;
using Connectly.Application.Chat.Dtos;
using Connectly.Application.Chat.Queries.GetConversations;
using Connectly.Application.Chat.Queries.GetMessageReactions;
using Connectly.Application.Chat.Queries.GetMessagesWith;
using Connectly.Application.Chat.Queries.GetUnreadMessageCount;
using Connectly.Application.Common.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Connectly.Api.Controllers;

public record SendMessageRequest(string Content);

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
        => Ok(await sender.Send(new SendMessageCommand(userId, body.Content), ct));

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
