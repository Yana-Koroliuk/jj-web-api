using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Quotas;
using JAM.Application.DTOs;

namespace JAM.Application.Users.GetQuotas;

public record GetUserQuotasQuery() : IQuery<UserQuotasDto>;

public sealed class GetUserQuotasQueryHandler(IUserQuotaSnapshotService quotaSnapshotService)
    : IQueryHandler<GetUserQuotasQuery, UserQuotasDto>
{
    public async Task<UserQuotasDto> Handle(GetUserQuotasQuery request, CancellationToken cancellationToken)
    {
        var snapshot = await quotaSnapshotService.GetCurrentUserSnapshotAsync(cancellationToken);

        return new UserQuotasDto(
            UserHasPro: snapshot.UserHasPro,
            AiPersona: new AiPersonaQuotasDto(
                ActiveTotal: snapshot.AiPersona.ActiveTotal,
                ActiveCustom: snapshot.AiPersona.ActiveCustom,
                TotalMax: snapshot.AiPersona.TotalMax,
                CustomMax: snapshot.AiPersona.CustomMax,
                ReachedTotalLimit: snapshot.AiPersona.ReachedTotalLimit,
                ReachedCustomLimit: snapshot.AiPersona.ReachedCustomLimit),
            AiAnalysis: new AiAnalysisQuotasDto(
                UsedToday: snapshot.AiAnalysis.UsedToday,
                PerDayMax: snapshot.AiAnalysis.PerDayMax,
                ReachedDailyLimit: snapshot.AiAnalysis.ReachedDailyLimit,
                ResetAtUtc: snapshot.AiAnalysis.ResetAtUtc),
            UserPattern: new UserPatternQuotasDto(
                UsedToday: snapshot.UserPattern.UsedToday,
                PerDayMax: snapshot.UserPattern.PerDayMax,
                ReachedDailyLimit: snapshot.UserPattern.ReachedDailyLimit,
                ResetAtUtc: snapshot.UserPattern.ResetAtUtc));
    }
}
