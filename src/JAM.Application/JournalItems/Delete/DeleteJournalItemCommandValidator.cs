using FluentValidation;

namespace JAM.Application.JournalItems.Delete;

public class DeleteJournalItemCommandValidator : AbstractValidator<DeleteJournalItemCommand>
{
    public DeleteJournalItemCommandValidator()
    {
        RuleFor(x => x.Id).NotNull().GreaterThan(0);
    }
}
