using JAM.Application.DTOs;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Stripe;

namespace JAM.Application.Queries.Subscriptions;

public record GetAllSubscriptionsQuery() : IRequest<List<SubscriptionDto>>;

public class GetAllSubscriptionsQueryHandler(IApplicationDbContext context, IUserContext userContext, SubscriptionService subscriptionService) : IRequestHandler<GetAllSubscriptionsQuery, List<SubscriptionDto>>
{
    public async Task<List<SubscriptionDto>> Handle(GetAllSubscriptionsQuery request, CancellationToken cancellationToken)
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
