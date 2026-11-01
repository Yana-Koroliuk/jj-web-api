using JAM.Application.Abstractions.Quotas;

namespace JAM.Application.UserPatterns.Create;

public sealed class CreateUserPatternsQuotasValidator(IUserQuotaSnapshotService quotaSnapshotService) : IQuotasValidator<CreateUserPatternsCommand>
{
    public async Task<IReadOnlyList<string>> ValidateAsync(CreateUserPatternsCommand command, CancellationToken cancellationToken)
    {
        var errors = new List<string>();

        var snapshot = await quotaSnapshotService.GetCurrentUserSnapshotAsync(cancellationToken);

        if (snapshot.UserHasPro)
        {
            return errors;
        }

        if (snapshot.UserPattern.ReachedDailyLimit)
        {
            errors.Add($"Free plan allows up to {snapshot.UserPattern.PerDayMax} user pattern generations per day.");
        }

        return errors;
    }
}
