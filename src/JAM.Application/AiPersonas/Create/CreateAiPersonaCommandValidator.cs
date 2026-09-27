using FluentValidation;
using JAM.Domain.AiPersonas;

namespace JAM.Application.AiPersonas.Create;

public class CreateAiPersonaCommandValidator : AbstractValidator<CreateAiPersonaCommand>
{
    public CreateAiPersonaCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);

        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);

        RuleFor(x => x.Characteristics).MaximumLength(200);

        RuleFor(x => x.AvatarSource).NotEmpty().MaximumLength(1024);

        RuleFor(x => x.Type)
            .NotEmpty()
            .IsEnumName(typeof(AiPersonaType), caseSensitive: false);

        RuleFor(x => x.Visibility)
            .NotEmpty()
            .IsEnumName(typeof(AiPersonaVisibility), caseSensitive: false);
    }
}
