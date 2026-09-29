using FluentValidation;
using JAM.Domain.Abstractions;
using JAM.Domain.AiPersonas;

namespace JAM.Application.AiPersonas.Get;

public class GetAiPersonasQueryValidator : AbstractValidator<GetAiPersonasQuery>
{
    public GetAiPersonasQueryValidator()
    {
        When(x => !string.IsNullOrWhiteSpace(x.Visibility), () =>
        {
            RuleFor(x => x.Visibility!)
                .IsEnumName(typeof(AiPersonaVisibility), caseSensitive: false);
        });

        When(x => !string.IsNullOrWhiteSpace(x.Status), () =>
        {
            RuleFor(x => x.Status!)
                .IsEnumName(typeof(EntityStatus), caseSensitive: false);
        });
    }
}
