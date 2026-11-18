using FluentValidation;
using JAM.Domain.AiPersonas;

namespace JAM.Application.AiPersonas.CreatePublic;

public sealed class CreatePublicAiPersonaCommandValidator : AbstractValidator<CreatePublicAiPersonaCommand>
{
    public CreatePublicAiPersonaCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);

        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);

        RuleFor(x => x.Characteristics).MaximumLength(200);

        RuleFor(x => x.VoiceProfile).MaximumLength(1000);

        RuleFor(x => x.AvatarSource).NotEmpty().MaximumLength(1024);

        RuleFor(x => x.Type)
            .NotEmpty()
            .IsEnumName(typeof(AiPersonaType), caseSensitive: false);

        RuleFor(x => x.AdoptionCount).GreaterThanOrEqualTo(0);
    }
}
