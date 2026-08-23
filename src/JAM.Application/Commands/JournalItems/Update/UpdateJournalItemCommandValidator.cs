using FluentValidation;

namespace JAM.Application.Commands.JournalItems.Update;

public class UpdateJournalItemCommandValidator : AbstractValidator<UpdateJournalItemCommand>
{
    public UpdateJournalItemCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotNull().WithMessage("Id is required.")
            .GreaterThan(0).WithMessage("Id must be a positive number.");

        RuleFor(x => x.Content)
            .NotEmpty().WithMessage("Content is required.")
            .MaximumLength(5000).WithMessage("Content cannot exceed 5000 characters.");

        RuleFor(x => x.Mood)
            .GreaterThanOrEqualTo(0).When(x => x.Mood.HasValue)
            .LessThanOrEqualTo(10).When(x => x.Mood.HasValue)
            .WithMessage("Mood must be between 0 and 10 if provided.");

        RuleForEach(x => x.TagIds)
            .GreaterThan(0).WithMessage("Each TagId must be a positive number.");
    }
}
