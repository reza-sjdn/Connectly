using FluentValidation;

namespace Connectly.Application.Groups.Commands.SendGroupMessage;

public class SendGroupMessageCommandValidator : AbstractValidator<SendGroupMessageCommand>
{
    public SendGroupMessageCommandValidator()
    {
        RuleFor(x => x.Content).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.ReplyToMessageId).NotEqual(Guid.Empty).When(x => x.ReplyToMessageId.HasValue);
    }
}
