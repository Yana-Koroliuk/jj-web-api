using FluentValidation;

namespace JAM.Application.Tags.Create;

public class CreateTagCommandValidator : AbstractValidator<CreateTagCommand>
{
    public CreateTagCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().Length(1, 30);

        RuleFor(x => x.Color).NotEmpty().Length(1, 7);
    }
}
