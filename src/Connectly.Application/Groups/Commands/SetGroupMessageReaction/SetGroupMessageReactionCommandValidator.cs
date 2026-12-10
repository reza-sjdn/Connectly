using FluentValidation;

namespace Connectly.Application.Groups.Commands.SetGroupMessageReaction;

public class SetGroupMessageReactionCommandValidator : AbstractValidator<SetGroupMessageReactionCommand>
{
    public SetGroupMessageReactionCommandValidator() => RuleFor(x => x.Type).IsInEnum();
}
