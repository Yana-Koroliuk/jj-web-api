using FluentValidation;

namespace JAM.Application.Commands.Tags.Create;

public class CreateTagCommandValidator : AbstractValidator<CreateTagCommand>
{
    public CreateTagCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().Length(1, 30);
    }
}
