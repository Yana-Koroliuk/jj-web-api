using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Quotas;
using JAM.Application.Abstractions.Security;
using JAM.Domain.Abstractions;
using JAM.Domain.Abstractions.Constants;
using JAM.Domain.AiPersonas;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiPersonas.Create;

public sealed class CreateAiPersonaQuotasValidator(IApplicationDbContext context, IUserContext userContext) : IQuotasValidator<CreateAiPersonaCommand>
{
    public async Task<IReadOnlyList<string>> ValidateAsync(CreateAiPersonaCommand command, CancellationToken cancellationToken)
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

        const int mentorsTotalMax = 3;
        const int mentorsCustomMax = 1;

        var totalUsed = await context.AiPersonas
            .Where(x => x.UserId == userContext.UserId && x.Status == EntityStatus.Active)
            .CountAsync(cancellationToken);

        if (totalUsed >= mentorsTotalMax)
        {
            errors.Add($"Free plan allows up to {mentorsTotalMax} mentors.");
        }

        if (Enum.TryParse<AiPersonaType>(command.Type, ignoreCase: true, out var personaType) && personaType == AiPersonaType.Custom)
        {
            var customUsed = await context.AiPersonas
                .Where(x => x.UserId == userContext.UserId && x.Status == EntityStatus.Active && x.Type == AiPersonaType.Custom)
                .CountAsync(cancellationToken);

            if (customUsed >= mentorsCustomMax)
            {
                errors.Add($"Free plan allows up to {mentorsCustomMax} custom mentors.");
            }
        }

        return errors;
    }
}
