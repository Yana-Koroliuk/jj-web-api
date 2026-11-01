using FluentValidation;

namespace JAM.Application.AiPersonas.Update;

public class UpdateAiPersonaCommandValidator : AbstractValidator<UpdateAiPersonaCommand>
{
    public UpdateAiPersonaCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);

        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);

        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);

        RuleFor(x => x.Characteristics).MaximumLength(200);

        RuleFor(x => x.VoiceProfile).MaximumLength(1000);

        RuleFor(x => x.AvatarSource).NotEmpty().MaximumLength(1024);
    }
}
