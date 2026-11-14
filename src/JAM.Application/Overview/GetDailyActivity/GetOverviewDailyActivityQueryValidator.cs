using FluentValidation;
using JAM.Application.Overview;

namespace JAM.Application.Overview.GetDailyActivity;

public sealed class GetOverviewDailyActivityQueryValidator : AbstractValidator<GetOverviewDailyActivityQuery>
{
    public GetOverviewDailyActivityQueryValidator()
    {
        When(x => !string.IsNullOrWhiteSpace(x.Timezone), () =>
        {
            RuleFor(x => x.Timezone!)
                .Must(OverviewTimeZoneResolver.TryResolve)
                .WithMessage(OverviewTimeZoneResolver.InvalidTimezoneMessage);
        });
    }
}
