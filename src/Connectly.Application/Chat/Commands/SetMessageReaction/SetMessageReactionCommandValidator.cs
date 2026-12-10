using FluentValidation;

namespace Connectly.Application.Chat.Commands.SetMessageReaction;

public class SetMessageReactionCommandValidator : AbstractValidator<SetMessageReactionCommand>
{
    public SetMessageReactionCommandValidator() => RuleFor(x => x.Type).IsInEnum();
}
