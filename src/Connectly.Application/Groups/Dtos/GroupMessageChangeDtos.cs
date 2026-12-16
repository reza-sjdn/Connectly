namespace Connectly.Application.Groups.Models;

/// <summary>Real-time payload and response of an edit. EditedAtUtc is null only when nothing actually changed.</summary>
public record GroupMessageEditedDto(Guid Id, Guid GroupId, string Content, DateTime? EditedAtUtc);

/// <summary>Real-time payload: the message was deleted for every member.</summary>
public record GroupMessageDeletedDto(Guid Id, Guid GroupId);
