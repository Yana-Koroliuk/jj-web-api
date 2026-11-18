using FluentValidation;
using JAM.Application.Overview;

namespace JAM.Application.Overview.GetMoodTrends;

public sealed class GetOverviewMoodTrendsQueryValidator : AbstractValidator<GetOverviewMoodTrendsQuery>
{
    public GetOverviewMoodTrendsQueryValidator()
    {
        When(x => !string.IsNullOrWhiteSpace(x.Timezone), () =>
        {
            RuleFor(x => x.Timezone!)
                .Must(OverviewTimeZoneResolver.TryResolve)
                .WithMessage(OverviewTimeZoneResolver.InvalidTimezoneMessage);
        });

        When(x => !string.IsNullOrWhiteSpace(x.Period), () =>
        {
            RuleFor(x => x.Period!)
                .Must(OverviewPeriodParser.TryParse)
                .WithMessage(OverviewPeriodParser.InvalidPeriodMessage);
        });
    }
}
