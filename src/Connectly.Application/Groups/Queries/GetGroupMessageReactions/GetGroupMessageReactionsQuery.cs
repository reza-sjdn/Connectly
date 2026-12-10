using Connectly.Application.Common.Dtos;
using MediatR;

namespace Connectly.Application.Groups.Queries.GetGroupMessageReactions;

/// <summary>"Who reacted" list of a group chat message (members only).</summary>
public record GetGroupMessageReactionsQuery(Guid GroupId, Guid MessageId) : IRequest<IReadOnlyList<ReactionDetailDto>>;
