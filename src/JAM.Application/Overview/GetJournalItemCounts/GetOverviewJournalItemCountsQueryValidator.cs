using FluentValidation;
using JAM.Application.Overview;

namespace JAM.Application.Overview.GetJournalItemCounts;

public sealed class GetOverviewJournalItemCountsQueryValidator : AbstractValidator<GetOverviewJournalItemCountsQuery>
{
    public GetOverviewJournalItemCountsQueryValidator()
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
