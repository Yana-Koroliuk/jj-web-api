using FluentValidation;

namespace JAM.Application.ActionItems.ConvertRecommendation;

public class ConvertRecommendationToActionItemCommandValidator : AbstractValidator<ConvertRecommendationToActionItemCommand>
{
    public ConvertRecommendationToActionItemCommandValidator()
    {
        RuleFor(x => x.AiAnalysisId).GreaterThan(0);

        RuleFor(x => x.RecommendationIndex).GreaterThanOrEqualTo(0);
    }
}
