using FluentValidation;

namespace JAM.Application.JournalItems.UpdateContent;

public class UpdateJournalItemContentCommandValidator : AbstractValidator<UpdateJournalItemContentCommand>
{
    public UpdateJournalItemContentCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);

        RuleFor(x => x.ContentPlain)
            .NotNull()
            .MaximumLength(5000);

        RuleFor(x => x.ContentJson).NotNull();
    }
}
