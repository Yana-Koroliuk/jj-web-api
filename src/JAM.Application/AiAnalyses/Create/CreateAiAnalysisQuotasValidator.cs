using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Quotas;
using JAM.Application.Abstractions.Security;
using JAM.Domain.Abstractions.Constants;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiAnalyses.Create;

public sealed class CreateAiAnalysisQuotasValidator(IApplicationDbContext context, IUserContext userContext) : IQuotasValidator<CreateAiAnalysisCommand>
{
    public async Task<IReadOnlyList<string>> ValidateAsync(CreateAiAnalysisCommand command, CancellationToken cancellationToken)
    {
        var errors = new List<string>();

        var isPro = await context.StripeMappings
            .AsNoTracking()
            .Where(sm => sm.UserId == userContext.UserId)
            .SelectMany(sm => sm.Features.Select(f => f.Name))
            .AnyAsync(name => name == FeatureFlags.ProFeature, cancellationToken);

        if (isPro)
        {
            return errors;
        }

        const int maxAnalysesPerDay = 3;

        var now = DateTimeOffset.UtcNow;
        var today = now.Date;
        var tomorrow = today.AddDays(1);

        var usedToday = await context.AiAnalyses
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId
                        && x.CreatedOn >= today
                        && x.CreatedOn < tomorrow)
            .CountAsync(cancellationToken);

        if (usedToday >= maxAnalysesPerDay)
        {
            errors.Add($"Free plan allows up to {maxAnalysesPerDay} AI analyses per day.");
        }

        return errors;
    }
}
