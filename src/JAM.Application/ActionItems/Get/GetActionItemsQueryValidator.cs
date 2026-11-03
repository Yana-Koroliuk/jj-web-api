using FluentValidation;

namespace JAM.Application.ActionItems.Get;

public class GetActionItemsQueryValidator : AbstractValidator<GetActionItemsQuery>
{
    public GetActionItemsQueryValidator()
    {
        RuleFor(x => x.JournalItemId)
            .GreaterThan(0)
            .When(x => x.JournalItemId.HasValue);
    }
}
