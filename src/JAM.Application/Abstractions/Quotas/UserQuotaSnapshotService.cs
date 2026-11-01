using JAM.Application.Abstractions.Configuration;
using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Security;
using JAM.Domain.Abstractions;
using JAM.Domain.Abstractions.Constants;
using JAM.Domain.AiPersonas;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace JAM.Application.Abstractions.Quotas;

public sealed class UserQuotaSnapshotService(
    IApplicationDbContext context,
    IUserContext userContext,
    IOptions<FreeTierQuotaOptions> options) : IUserQuotaSnapshotService
{
    private UserQuotaSnapshot? _snapshot;

    public async Task<UserQuotaSnapshot> GetCurrentUserSnapshotAsync(CancellationToken cancellationToken)
    {
        if (_snapshot is not null)
        {
            return _snapshot;
        }

        _snapshot = await BuildSnapshotAsync(cancellationToken);

        return _snapshot;
    }

    private async Task<UserQuotaSnapshot> BuildSnapshotAsync(CancellationToken cancellationToken)
    {
        var limits = options.Value;

        var nowUtc = DateTimeOffset.UtcNow;
        var dayStartUtc = new DateTimeOffset(nowUtc.UtcDateTime.Date, TimeSpan.Zero);
        var resetAtUtc = dayStartUtc.AddDays(1);

        var isPro = await context.StripeMappings
            .AsNoTracking()
            .Where(sm => sm.UserId == userContext.UserId)
            .SelectMany(sm => sm.Features.Select(f => f.Name))
            .AnyAsync(name => name == FeatureFlags.ProFeature, cancellationToken);

        var activeTotal = await context.AiPersonas
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId && x.Status == EntityStatus.Active)
            .CountAsync(cancellationToken);

        var activeCustom = await context.AiPersonas
            .AsNoTracking()
            .Where(x =>
                x.UserId == userContext.UserId &&
                x.Status == EntityStatus.Active &&
                x.Type == AiPersonaType.Custom)
            .CountAsync(cancellationToken);

        var analysesUsedToday = await context.AiAnalysisQuotaUsages
            .AsNoTracking()
            .Where(x =>
                x.UserId == userContext.UserId &&
                x.CreatedOn >= dayStartUtc &&
                x.CreatedOn < resetAtUtc)
            .CountAsync(cancellationToken);

        var userPatternsUsedToday = await context.UserPatternQuotaUsages
            .AsNoTracking()
            .Where(x =>
                x.UserId == userContext.UserId &&
                x.CreatedOn >= dayStartUtc &&
                x.CreatedOn < resetAtUtc)
            .CountAsync(cancellationToken);

        var aiPersona = new AiPersonaQuotaSnapshot(
            ActiveTotal: activeTotal,
            ActiveCustom: activeCustom,
            TotalMax: limits.AiPersonasTotal,
            CustomMax: limits.AiPersonasCustom,
            ReachedTotalLimit: !isPro && activeTotal >= limits.AiPersonasTotal,
            ReachedCustomLimit: !isPro && activeCustom >= limits.AiPersonasCustom);

        var aiAnalysis = new AiAnalysisQuotaSnapshot(
            UsedToday: analysesUsedToday,
            PerDayMax: limits.AiAnalysesPerDay,
            ReachedDailyLimit: !isPro && analysesUsedToday >= limits.AiAnalysesPerDay,
            ResetAtUtc: resetAtUtc);

        var userPattern = new UserPatternQuotaSnapshot(
            UsedToday: userPatternsUsedToday,
            PerDayMax: limits.UserPatternsPerDay,
            ReachedDailyLimit: !isPro && userPatternsUsedToday >= limits.UserPatternsPerDay,
            ResetAtUtc: resetAtUtc);

        return new UserQuotaSnapshot(
            UserHasPro: isPro,
            AiPersona: aiPersona,
            AiAnalysis: aiAnalysis,
            UserPattern: userPattern);
    }
}
