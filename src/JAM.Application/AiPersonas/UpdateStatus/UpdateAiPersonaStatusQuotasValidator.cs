using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Quotas;
using JAM.Application.Abstractions.Security;
using JAM.Domain.Abstractions;
using JAM.Domain.AiPersonas;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiPersonas.UpdateStatus;

public sealed class UpdateAiPersonaStatusQuotasValidator(
    IApplicationDbContext context,
    IUserContext userContext,
    IUserQuotaSnapshotService quotaSnapshotService) : IQuotasValidator<UpdateAiPersonaStatusCommand>
{
    public async Task<IReadOnlyList<string>> ValidateAsync(UpdateAiPersonaStatusCommand command, CancellationToken cancellationToken)
    {
        var errors = new List<string>();

        if (command.Status != EntityStatus.Active)
        {
            return errors;
        }

        var aiPersona = await context.AiPersonas
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (aiPersona is null || aiPersona.Status == EntityStatus.Active)
        {
            return errors;
        }

        var snapshot = await quotaSnapshotService.GetCurrentUserSnapshotAsync(cancellationToken);

        if (snapshot.UserHasPro)
        {
            return errors;
        }

        if (snapshot.AiPersona.ReachedTotalLimit)
        {
            errors.Add($"Free plan allows up to {snapshot.AiPersona.TotalMax} mentors.");
        }

        if (aiPersona.Type == AiPersonaType.Custom && snapshot.AiPersona.ReachedCustomLimit)
        {
            errors.Add($"Free plan allows up to {snapshot.AiPersona.CustomMax} custom mentors.");
        }

        return errors;
    }
}
