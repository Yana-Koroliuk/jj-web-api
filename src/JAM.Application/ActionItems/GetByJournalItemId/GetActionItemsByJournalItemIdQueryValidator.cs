using FluentValidation;

namespace JAM.Application.ActionItems.GetByJournalItemId;

public class GetActionItemsByJournalItemIdQueryValidator : AbstractValidator<GetActionItemsByJournalItemIdQuery>
{
    public GetActionItemsByJournalItemIdQueryValidator()
    {
        RuleFor(x => x.JournalItemId).GreaterThan(0);
    }
}
