using JAM.Application.Abstractions.Quotas;
using JAM.Domain.AiPersonas;

namespace JAM.Application.AiPersonas.Create;

public sealed class CreateAiPersonaQuotasValidator(IUserQuotaSnapshotService quotaSnapshotService) : IQuotasValidator<CreateAiPersonaCommand>
{
    public async Task<IReadOnlyList<string>> ValidateAsync(CreateAiPersonaCommand command, CancellationToken cancellationToken)
    {
        var errors = new List<string>();

        var snapshot = await quotaSnapshotService.GetCurrentUserSnapshotAsync(cancellationToken);

        if (snapshot.UserHasPro)
        {
            return errors;
        }

        if (snapshot.AiPersona.ReachedTotalLimit)
        {
            errors.Add($"Free plan allows up to {snapshot.AiPersona.TotalMax} mentors.");
        }

        if (Enum.TryParse<AiPersonaType>(command.Type, ignoreCase: true, out var personaType) && personaType == AiPersonaType.Custom)
        {
            if (snapshot.AiPersona.ReachedCustomLimit)
            {
                errors.Add($"Free plan allows up to {snapshot.AiPersona.CustomMax} custom mentors.");
            }
        }

        return errors;
    }
}
