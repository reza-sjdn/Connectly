using Connectly.Application.Chat.Dtos;
using Connectly.Application.Common.Dtos;
using Connectly.Application.Groups.Models;
using Connectly.Application.Notifications.Dtos;
using Connectly.Application.Posts.Dtos;

namespace Connectly.Application.Common.Interfaces;

/// <summary>Pushes events to connected clients. Implemented with SignalR in the Api layer; must never throw.</summary>
public interface IRealtimeNotifier
{
    Task NotificationReceivedAsync(Guid userId, NotificationDto notification, int unreadCount, CancellationToken ct = default);
    Task MessageReceivedAsync(IEnumerable<Guid> userIds, MessageDto message, CancellationToken ct = default);
    Task MessageEditedAsync(IEnumerable<Guid> userIds, MessageEditedDto change, CancellationToken ct = default);
    Task MessageDeletedAsync(IEnumerable<Guid> userIds, MessageDeletedDto change, CancellationToken ct = default);
    Task GroupMessageEditedAsync(IEnumerable<Guid> userIds, GroupMessageEditedDto change, CancellationToken ct = default);
    Task GroupMessageDeletedAsync(IEnumerable<Guid> userIds, GroupMessageDeletedDto change, CancellationToken ct = default);
    Task MessagesReadAsync(Guid userId, Guid readerId, DateTime readAtUtc, CancellationToken ct = default);
    Task CommentAddedAsync(Guid userId, Guid postId, CommentDto comment, CancellationToken ct = default);
    Task GroupMessageReceivedAsync(IEnumerable<Guid> userIds, GroupMessageDto message, CancellationToken ct = default);
    Task MessageReactionsChangedAsync(IEnumerable<Guid> userIds, ReactionsChangedDto change, CancellationToken ct = default);
    Task GroupMessageReactionsChangedAsync(IEnumerable<Guid> userIds, ReactionsChangedDto change, CancellationToken ct = default);
    Task PostStatsChangedAsync(Guid userId, Guid postId, int likesCount, int commentsCount, CancellationToken ct = default);
}
