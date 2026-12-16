namespace Connectly.Application.Chat.Dtos;

/// <summary>Real-time payload and response of an edit. EditedAtUtc is null only when nothing actually changed.</summary>
public record MessageEditedDto(Guid Id, Guid ConversationId, string Content, DateTime? EditedAtUtc);

/// <summary>Real-time payload: the message is gone for the receiving user (deleted for everyone, or hidden for me).</summary>
public record MessageDeletedDto(Guid Id, Guid ConversationId);
