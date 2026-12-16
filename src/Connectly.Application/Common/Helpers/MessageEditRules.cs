using Connectly.Application.Common.Exceptions;
using Connectly.Domain.Entities.Chats.Enums;
using FluentValidation;
using FluentValidation.Results;

namespace Connectly.Application.Common.Helpers;

/// <summary>Telegram-style editing rules, shared by private chat and group chat.</summary>
public static class MessageEditRules
{
    /// <summary>Messages can be edited for 48 hours after they were sent. Deleting has no time limit.</summary>
    public static readonly TimeSpan Window = TimeSpan.FromHours(48);

    public static void EnsureEditable(MessageKind kind, DateTime createdAtUtc, DateTime nowUtc)
    {
        if (kind == MessageKind.Voice)
            throw new ForbiddenException("Voice messages cannot be edited.");
        if (nowUtc - createdAtUtc > Window)
            throw new ForbiddenException("Messages can only be edited within 48 hours after they were sent.");
    }

    /// <summary>A text message must keep some text; the caption of a photo, file or song may be cleared.</summary>
    public static string NormalizeContent(MessageKind kind, string? content)
    {
        var text = (content ?? string.Empty).Trim();
        if (kind == MessageKind.Text && text.Length == 0)
            throw new ValidationException([new ValidationFailure("Content", "A message cannot be empty. Delete it instead.")]);
        return text;
    }
}
