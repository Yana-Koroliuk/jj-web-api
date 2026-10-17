using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Quotas;
using JAM.Application.Abstractions.Security;
using JAM.Domain.AiPersonas;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiPersonas.Update;

public sealed class UpdateAiPersonaQuotasValidator(
    IApplicationDbContext context,
    IUserContext userContext,
    IUserQuotaSnapshotService quotaSnapshotService) : IQuotasValidator<UpdateAiPersonaCommand>
{
    public async Task<IReadOnlyList<string>> ValidateAsync(UpdateAiPersonaCommand command, CancellationToken cancellationToken)
    {
        var errors = new List<string>();

        var snapshot = await quotaSnapshotService.GetCurrentUserSnapshotAsync(cancellationToken);

        if (snapshot.UserHasPro)
        {
            return errors;
        }

        var aiPersona = await context.AiPersonas
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == command.Id && x.UserId == userContext.UserId, cancellationToken);

        if (aiPersona == null)
        {
            return errors;
        }

        if (aiPersona.Type != AiPersonaType.Custom)
        {
            errors.Add("Free plan allows customizing only custom mentors.");
        }

        return errors;
    }
}
