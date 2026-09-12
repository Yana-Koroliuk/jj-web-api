using FluentValidation;

namespace JAM.Application.Journals.Create;

public class CreateJournalCommandValidator : AbstractValidator<CreateJournalCommand>
{
    public CreateJournalCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().Length(1, 100);

        RuleFor(x => x.Description).MaximumLength(500);

        RuleFor(x => x.Color).NotEmpty().Length(1, 7);
    }
}
