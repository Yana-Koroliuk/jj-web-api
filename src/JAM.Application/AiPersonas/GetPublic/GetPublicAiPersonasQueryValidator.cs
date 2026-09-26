using FluentValidation;
using JAM.Domain.AiPersonas;

namespace JAM.Application.AiPersonas.GetPublic;

public class GetPublicAiPersonasQueryValidator : AbstractValidator<GetPublicAiPersonasQuery>
{
    public GetPublicAiPersonasQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);

        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);

        RuleFor(x => x.Query).MaximumLength(200);

        When(x => !string.IsNullOrWhiteSpace(x.Type), () =>
        {
            RuleFor(x => x.Type!)
                .IsEnumName(typeof(AiPersonaType), caseSensitive: false);
        });

        When(x => !string.IsNullOrWhiteSpace(x.Sort), () =>
        {
            RuleFor(x => x.Sort!)
                .IsEnumName(typeof(AiPersonaSortBy), caseSensitive: false);
        });

        When(x => !string.IsNullOrWhiteSpace(x.Order), () =>
        {
            RuleFor(x => x.Order!)
                .IsEnumName(typeof(AiPersonaSortOrder), caseSensitive: false);
        });
    }
}
