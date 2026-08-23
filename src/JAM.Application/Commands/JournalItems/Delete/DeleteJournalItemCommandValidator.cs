using FluentValidation;

namespace JAM.Application.Commands.JournalItems.Delete;

public class DeleteJournalItemCommandValidator : AbstractValidator<DeleteJournalItemCommand>
{
    public DeleteJournalItemCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotNull().WithMessage("Id is required.")
            .GreaterThan(0).WithMessage("Id must be a positive number.");
    }
}
