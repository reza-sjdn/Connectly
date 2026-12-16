using FluentValidation;

namespace Connectly.Application.Groups.Commands.EditGroupMessage;

public class EditGroupMessageCommandValidator : AbstractValidator<EditGroupMessageCommand>
{
    public EditGroupMessageCommandValidator() => RuleFor(x => x.Content).MaximumLength(2000);
}
