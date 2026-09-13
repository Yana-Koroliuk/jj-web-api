using FluentValidation;

namespace JAM.Application.Journals.Update;

public class UpdateJournalCommandValidator : AbstractValidator<UpdateJournalCommand>
{
    public UpdateJournalCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);

        RuleFor(x => x.Name).NotEmpty().Length(1, 100);

        RuleFor(x => x.Description).MaximumLength(500);

        RuleFor(x => x.Color).NotEmpty().Length(1, 7);
    }
}
