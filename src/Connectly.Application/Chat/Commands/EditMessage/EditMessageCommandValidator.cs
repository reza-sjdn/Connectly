using FluentValidation;

namespace Connectly.Application.Chat.Commands.EditMessage;

public class EditMessageCommandValidator : AbstractValidator<EditMessageCommand>
{
    // Emptiness depends on the message kind (a photo caption may be cleared), so the handler checks it.
    public EditMessageCommandValidator() => RuleFor(x => x.Content).MaximumLength(2000);
}
