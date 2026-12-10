using Connectly.Application.Common.Dtos;
using MediatR;

namespace Connectly.Application.Chat.Queries.GetMessageReactions;

/// <summary>"Who reacted" list of a private message (participants only).</summary>
public record GetMessageReactionsQuery(Guid MessageId) : IRequest<IReadOnlyList<ReactionDetailDto>>;
