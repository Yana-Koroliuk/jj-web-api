using JAM.Application.Abstractions.Quotas;

namespace JAM.Application.AiAnalyses.Create;

public sealed class CreateAiAnalysisQuotasValidator(IUserQuotaSnapshotService quotaSnapshotService) : IQuotasValidator<CreateAiAnalysisCommand>
{
    public async Task<IReadOnlyList<string>> ValidateAsync(CreateAiAnalysisCommand command, CancellationToken cancellationToken)
    {
        var errors = new List<string>();

        var snapshot = await quotaSnapshotService.GetCurrentUserSnapshotAsync(cancellationToken);

        if (snapshot.UserHasPro)
        {
            return errors;
        }

        if (snapshot.AiAnalysis.ReachedDailyLimit)
        {
            errors.Add($"Free plan allows up to {snapshot.AiAnalysis.PerDayMax} AI analyses per day.");
        }

        return errors;
    }
}
