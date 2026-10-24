using FluentValidation;
using JAM.Application.DTOs;

namespace JAM.Application.AiAnalyses.Create;

public sealed class AiAnalysisResultDtoValidator : AbstractValidator<AiAnalysisResultDto>
{
    public AiAnalysisResultDtoValidator()
    {
        RuleFor(x => x.Opening)
            .NotEmpty()
            .WithErrorCode("missing_opening");

        RuleFor(x => x.Summary)
            .NotEmpty()
            .WithErrorCode("missing_summary");

        RuleFor(x => x.Closing)
            .NotEmpty()
            .WithErrorCode("missing_closing");

        RuleFor(x => x.Insights)
            .NotNull()
            .WithErrorCode("insights_too_short")
            .Must(x => x is { Count: >= 2 })
            .WithErrorCode("insights_too_short");

        RuleFor(x => x.Insights)
            .Must(HasAtLeastOneEvidenceInsight)
            .WithErrorCode("evidence_missing")
            .When(x => x.Insights is not null);

        RuleForEach(x => x.Insights)
            .SetValidator(new AiAnalysisInsightDtoValidator());

        RuleFor(x => x.Recommendations)
            .NotNull()
            .WithErrorCode("recommendations_missing")
            .Must(x => x is { Count: >= 1 })
            .WithErrorCode("recommendations_missing");

        RuleForEach(x => x.Recommendations)
            .ChildRules(recommendation =>
            {
                recommendation.RuleFor(x => x.Title)
                    .NotEmpty()
                    .WithErrorCode("recommendation_item_incomplete");
                recommendation.RuleFor(x => x.Body)
                    .NotEmpty()
                    .WithErrorCode("recommendation_item_incomplete");
            });

        RuleFor(x => x.Mood)
            .Must(Enum.IsDefined)
            .WithErrorCode("invalid_mood");
    }

    private static bool HasAtLeastOneEvidenceInsight(IReadOnlyCollection<AiAnalysisInsightDto>? insights)
    {
        return insights is not null && insights.Any(x => !string.IsNullOrWhiteSpace(x.EvidenceFromText));
    }
}

public sealed class AiAnalysisInsightDtoValidator : AbstractValidator<AiAnalysisInsightDto>
{
    public AiAnalysisInsightDtoValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .WithErrorCode("insight_item_incomplete");

        RuleFor(x => x.Body)
            .NotEmpty()
            .WithErrorCode("insight_item_incomplete");
    }
}
