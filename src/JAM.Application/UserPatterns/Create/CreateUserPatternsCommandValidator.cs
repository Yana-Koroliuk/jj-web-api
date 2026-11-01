using FluentValidation;

namespace JAM.Application.UserPatterns.Create;

public sealed class CreateUserPatternsCommandValidator : AbstractValidator<CreateUserPatternsCommand>
{
    public CreateUserPatternsCommandValidator()
    {
        RuleFor(x => x.JournalItemId).GreaterThan(0);
    }
}
