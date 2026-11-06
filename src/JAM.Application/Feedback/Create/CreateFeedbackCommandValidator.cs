using FluentValidation;
using JAM.Domain.Feedback;

namespace JAM.Application.Feedback.Create;

public class CreateFeedbackCommandValidator : AbstractValidator<CreateFeedbackCommand>
{
    public CreateFeedbackCommandValidator()
    {
        RuleFor(x => x.Category)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(value => Enum.TryParse<FeedbackCategory>(value?.Trim(), ignoreCase: true, out _))
            .WithMessage("'{PropertyName}' has an invalid value.");

        RuleFor(x => x.Message)
            .Cascade(CascadeMode.Stop)
            .Must(value => !string.IsNullOrWhiteSpace(value))
            .WithMessage("'{PropertyName}' must not be empty.")
            .Must(value => value is not null && value.Trim().Length <= 2000)
            .WithMessage("'{PropertyName}' must be 2000 characters or fewer.");
    }
}
