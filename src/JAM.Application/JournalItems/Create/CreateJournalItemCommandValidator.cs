using FluentValidation;

namespace JAM.Application.JournalItems.Create;

public class CreateJournalItemCommandValidator : AbstractValidator<CreateJournalItemCommand>
{
    public CreateJournalItemCommandValidator()
    {
        RuleFor(x => x.JournalId).NotNull().GreaterThan(0);

        RuleFor(x => x.ContentPlain).MaximumLength(5000);

        RuleFor(x => x.Mood)
            .GreaterThanOrEqualTo(0).When(x => x.Mood.HasValue)
            .LessThanOrEqualTo(5).When(x => x.Mood.HasValue);

        RuleForEach(x => x.TagIds).GreaterThan(0);
    }
}
