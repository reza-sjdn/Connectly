using Connectly.Application.Chat.Dtos;
using Connectly.Application.Common.Dtos;
using Connectly.Application.Common.Interfaces;
using Connectly.Application.Groups.Models;
using Connectly.Application.Notifications.Dtos;
using Connectly.Application.Posts.Dtos;
using Microsoft.AspNetCore.SignalR;

namespace Connectly.Api.Realtime;

public class SignalRNotifier(IHubContext<AppHub> hub, ILogger<SignalRNotifier> logger) : IRealtimeNotifier
{
    public Task NotificationReceivedAsync(Guid userId, NotificationDto notification, int unreadCount, CancellationToken ct = default)
        => SendAsync([userId], "NotificationReceived", [notification, unreadCount], ct);

    public Task MessageReceivedAsync(IEnumerable<Guid> userIds, MessageDto message, CancellationToken ct = default)
        => SendAsync(userIds, "MessageReceived", [message], ct);

    public Task MessageEditedAsync(IEnumerable<Guid> userIds, MessageEditedDto change, CancellationToken ct = default)
        => SendAsync(userIds, "MessageEdited", [change], ct);

    public Task MessageDeletedAsync(IEnumerable<Guid> userIds, MessageDeletedDto change, CancellationToken ct = default)
        => SendAsync(userIds, "MessageDeleted", [change], ct);

    public Task GroupMessageEditedAsync(IEnumerable<Guid> userIds, GroupMessageEditedDto change, CancellationToken ct = default)
        => SendAsync(userIds, "GroupMessageEdited", [change], ct);

    public Task GroupMessageDeletedAsync(IEnumerable<Guid> userIds, GroupMessageDeletedDto change, CancellationToken ct = default)
        => SendAsync(userIds, "GroupMessageDeleted", [change], ct);

    public Task MessagesReadAsync(Guid userId, Guid readerId, DateTime readAtUtc, CancellationToken ct = default)
        => SendAsync([userId], "MessagesRead", [readerId, readAtUtc], ct);

    public Task CommentAddedAsync(Guid userId, Guid postId, CommentDto comment, CancellationToken ct = default)
        => SendAsync([userId], "CommentAdded", [postId, comment], ct);

    public Task GroupMessageReceivedAsync(IEnumerable<Guid> userIds, GroupMessageDto message, CancellationToken ct = default)
        => SendAsync(userIds, "GroupMessageReceived", [message], ct);

    public Task MessageReactionsChangedAsync(IEnumerable<Guid> userIds, ReactionsChangedDto change, CancellationToken ct = default)
        => SendAsync(userIds, "MessageReactionsChanged", [change], ct);

    public Task GroupMessageReactionsChangedAsync(IEnumerable<Guid> userIds, ReactionsChangedDto change, CancellationToken ct = default)
        => SendAsync(userIds, "GroupMessageReactionsChanged", [change], ct);

    public Task PostStatsChangedAsync(Guid userId, Guid postId, int likesCount, int commentsCount, CancellationToken ct = default)
        => SendAsync([userId], "PostStatsChanged", [postId, likesCount, commentsCount], ct);

    // Real-time is best effort: a push failure must never fail the request that triggered it.
    private async Task SendAsync(IEnumerable<Guid> userIds, string method, object?[] args, CancellationToken ct)
    {
        try
        {
            var users = userIds.Distinct().Select(id => id.ToString()).ToList();
            await hub.Clients.Users(users).SendCoreAsync(method, args, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "SignalR push '{Method}' failed", method);
        }
    }
}
