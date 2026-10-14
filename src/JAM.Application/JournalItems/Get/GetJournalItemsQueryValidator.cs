using FluentValidation;

namespace JAM.Application.JournalItems.Get;

public class GetJournalItemsQueryValidator : AbstractValidator<GetJournalItemsQuery>
{
    public GetJournalItemsQueryValidator()
    {
        RuleFor(x => x.JournalId)
            .GreaterThan(0)
            .When(x => x.JournalId.HasValue);

        RuleFor(x => x.Query)
            .MaximumLength(200);

        RuleForEach(x => x.TagIds)
            .GreaterThan(0);

        RuleForEach(x => x.Moods)
            .InclusiveBetween(0, 5);
    }
}
