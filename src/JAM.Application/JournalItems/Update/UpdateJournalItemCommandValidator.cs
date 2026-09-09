using FluentValidation;

namespace JAM.Application.JournalItems.Update;

public class UpdateJournalItemCommandValidator : AbstractValidator<UpdateJournalItemCommand>
{
    public UpdateJournalItemCommandValidator()
    {
        RuleFor(x => x.Id).NotNull().GreaterThan(0);

        RuleFor(x => x.ContentPlain).MaximumLength(5000);

        RuleFor(x => x.Mood)
            .GreaterThanOrEqualTo(0).When(x => x.Mood.HasValue)
            .LessThanOrEqualTo(5).When(x => x.Mood.HasValue);

        RuleForEach(x => x.TagIds).GreaterThan(0);
    }
}
