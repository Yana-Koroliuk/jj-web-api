using FluentValidation;
using JAM.Domain.Abstractions;

namespace JAM.Application.AiPersonas.Get;

public class GetAiPersonasQueryValidator : AbstractValidator<GetAiPersonasQuery>
{
    public GetAiPersonasQueryValidator()
    {
        When(x => !string.IsNullOrWhiteSpace(x.Status), () =>
        {
            RuleFor(x => x.Status!)
                .IsEnumName(typeof(EntityStatus), caseSensitive: false);
        });
    }
}
