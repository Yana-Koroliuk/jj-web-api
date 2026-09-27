using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;
using Stripe;

namespace JAM.Application.Stripe.GetSubscriptions;

public record GetSubscriptionsQuery() : IQuery<List<SubscriptionDto>>;

public class GetSubscriptionsQueryHandler(IApplicationDbContext context, IUserContext userContext, SubscriptionService subscriptionService) : IQueryHandler<GetSubscriptionsQuery, List<SubscriptionDto>>
{
    public async Task<List<SubscriptionDto>> Handle(GetSubscriptionsQuery request, CancellationToken cancellationToken)
    {
        var userId = userContext.UserId;

        var stripeMapping = await context.StripeMappings.FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        if (stripeMapping is null)
        {
            return [];
        }

        var subscriptionListOptions = new SubscriptionListOptions
        {
            Customer = stripeMapping.CustomerId,
            Status = "all"
        };

        var subscriptions = await subscriptionService.ListAsync(subscriptionListOptions, null, cancellationToken);

        var userSubscriptions = subscriptions.Select(s => new SubscriptionDto(s.Id, s.Status)).ToList();

        return userSubscriptions;
    }
}
