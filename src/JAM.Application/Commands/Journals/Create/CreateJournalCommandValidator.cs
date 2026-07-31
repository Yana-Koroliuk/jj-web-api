using FluentValidation;

namespace JAM.Application.Commands.Journals.Create;

public class CreateJournalCommandValidator : AbstractValidator<CreateJournalCommand>
{
    public CreateJournalCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().Length(1, 100);
    }
}
