using FluentValidation;

namespace JAM.Application.Commands.AiPersonas.Update;

public class UpdateAiPersonaCommandValidator : AbstractValidator<UpdateAiPersonaCommand>
{
    public UpdateAiPersonaCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);

        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);

        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);

        RuleFor(x => x.Characteristics).MaximumLength(200);
    }
}
