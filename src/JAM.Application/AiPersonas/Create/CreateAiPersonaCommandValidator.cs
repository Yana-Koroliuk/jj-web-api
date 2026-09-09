using FluentValidation;

namespace JAM.Application.AiPersonas.Create;

public class CreateAiPersonaCommandValidator : AbstractValidator<CreateAiPersonaCommand>
{
    public CreateAiPersonaCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);

        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);

        RuleFor(x => x.Characteristics).MaximumLength(200);
    }
}
