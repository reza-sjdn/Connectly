using Connectly.Application.Common.Dtos;

namespace Connectly.Application.Groups.Models;

public record GroupMessageDto(Guid Id, Guid GroupId, AuthorDto Sender, string Content, DateTime CreatedAtUtc)
{
    /// <summary>Reaction chips under the message. Empty for a brand-new message; filled when history is loaded.</summary>
    public IReadOnlyList<ReactionSummaryDto> Reactions { get; init; } = [];
}
