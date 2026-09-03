using JAM.Application.DTOs;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Queries.Subscriptions;
public record GetSubscriptionFeaturesForUser() : IRequest<SubscriptionFeaturesDto>;

public class GetSubscriptionFeaturesForUserHandler(IUserContext userContext, IApplicationDbContext context) : IRequestHandler<GetSubscriptionFeaturesForUser, SubscriptionFeaturesDto>
{
    public async Task<SubscriptionFeaturesDto> Handle(GetSubscriptionFeaturesForUser request, CancellationToken cancellationToken)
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
