using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Quotas;
using JAM.Application.Abstractions.Security;
using JAM.Domain.Abstractions;
using JAM.Domain.AiPersonas;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiPersonas.Adopt;

public sealed class AdoptAiPersonaQuotasValidator(
    IApplicationDbContext context,
    IUserContext userContext,
    IUserQuotaSnapshotService quotaSnapshotService) : IQuotasValidator<AdoptAiPersonaCommand>
{
    public async Task<IReadOnlyList<string>> ValidateAsync(AdoptAiPersonaCommand command, CancellationToken cancellationToken)
    {
        var errors = new List<string>();
        var snapshot = await quotaSnapshotService.GetCurrentUserSnapshotAsync(cancellationToken);

        if (snapshot.UserHasPro)
        {
            return errors;
        }

        var source = await context.AiPersonas
            .AsNoTracking()
            .Where(x => x.Id == command.Id)
            .Select(x => new { x.UserId, x.Type, x.Status, x.Visibility })
            .FirstOrDefaultAsync(cancellationToken);

        if (source is null
            || source.UserId == userContext.UserId
            || source.Status != EntityStatus.Active
            || source.Visibility != AiPersonaVisibility.Public)
        {
            return errors;
        }

        if (snapshot.AiPersona.ReachedTotalLimit)
        {
            errors.Add($"Free plan allows up to {snapshot.AiPersona.TotalMax} mentors.");
        }

        if (source.Type == AiPersonaType.Custom && snapshot.AiPersona.ReachedCustomLimit)
        {
            errors.Add($"Free plan allows up to {snapshot.AiPersona.CustomMax} custom mentors.");
        }

        return errors;
    }
}
