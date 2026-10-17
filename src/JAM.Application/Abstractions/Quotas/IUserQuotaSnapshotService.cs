namespace JAM.Application.Abstractions.Quotas;

public interface IUserQuotaSnapshotService
{
    Task<UserQuotaSnapshot> GetCurrentUserSnapshotAsync(CancellationToken cancellationToken);
}
