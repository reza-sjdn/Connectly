using Connectly.Application.Common.Dtos;
using MediatR;

namespace Connectly.Application.Groups.Commands.RemoveGroupMessageReaction;

/// <summary>Removes my reaction from a group chat message (no-op if I had none). Returns the updated chips.</summary>
public record RemoveGroupMessageReactionCommand(Guid GroupId, Guid MessageId) : IRequest<IReadOnlyList<ReactionSummaryDto>>;
