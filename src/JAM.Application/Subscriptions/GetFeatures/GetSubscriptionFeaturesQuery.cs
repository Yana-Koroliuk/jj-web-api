using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Subscriptions.GetFeatures;

public record GetSubscriptionFeaturesQuery() : IQuery<SubscriptionFeaturesDto>;

public class GetSubscriptionFeaturesQueryHandler(IUserContext userContext, IApplicationDbContext context) : IQueryHandler<GetSubscriptionFeaturesQuery, SubscriptionFeaturesDto>
{
    public async Task<SubscriptionFeaturesDto> Handle(GetSubscriptionFeaturesQuery request, CancellationToken cancellationToken)
    {
        var stripeMapping = await context.StripeMappings
           .Include(sm => sm.Features)
           .FirstOrDefaultAsync(sm => sm.UserId == userContext.UserId, cancellationToken);

        if (stripeMapping == null)
        {
            return new SubscriptionFeaturesDto(null, []);
        }

        var features = stripeMapping.Features.OrderBy(f => f.Name)
            .Select(f => f.Name)
            .ToList();
        return new SubscriptionFeaturesDto(stripeMapping.CustomerId, features);
    }
}
