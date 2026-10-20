using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Configuration;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using JAM.Domain.Stripe;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;

namespace JAM.Application.Stripe.CreateSession;

public record CreateCheckoutSessionCommand(string PriceId) : ICommand<SessionDto>;

public class CreateCheckoutSessionCommandHandler(IApplicationDbContext context, IUserContext userContext,
    IOptions<StripeOptions> stripeOptions, IStripeClient stripeClient, CustomerService customerService, SubscriptionService subscriptionService) : ICommandHandler<CreateCheckoutSessionCommand, SessionDto>
{

    private static readonly int MAX_SUBSCRIPTIONS_PER_USER = 10;
    private readonly StripeOptions _stripeOptions = stripeOptions.Value;

    public async Task<SessionDto> Handle(CreateCheckoutSessionCommand request, CancellationToken cancellationToken)
    {
        var userId = userContext.UserId;
        var email = userContext.Email;

        var stripeMapping = await GetOrCreateStripeCustomer(userId, email, cancellationToken);

        var hasActiveSubscription = await HasActiveSubscription(stripeMapping.CustomerId, request.PriceId, cancellationToken);
        if (hasActiveSubscription)
        {
            throw new ConflictException($"User with Id={userId} and CustomerId={stripeMapping.CustomerId} already have an active subscription for this product");
        }

        var session = await CreateCheckoutSession(stripeMapping.CustomerId, request.PriceId, cancellationToken);
        return new SessionDto(session.Id, session.Url);
    }

    private async Task<StripeMapping> GetOrCreateStripeCustomer(Guid userId, string email, CancellationToken cancellationToken)
    {
        var stripeMapping = await context.StripeMappings.FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        if (stripeMapping is null)
        {
            var customerCreateOptions = new CustomerCreateOptions
            {
                Name = userId.ToString(),
                Email = email
            };

            var stripeCustomer = await customerService.CreateAsync(customerCreateOptions, null, cancellationToken);

            stripeMapping = new StripeMapping
            {
                UserId = userId,
                CustomerId = stripeCustomer.Id
            };

            context.StripeMappings.Add(stripeMapping);
            await context.SaveChangesAsync(cancellationToken);
        }

        return stripeMapping;
    }

    private async Task<bool> HasActiveSubscription(string customerId, string priceId, CancellationToken cancellationToken)
    {
        var option = new SubscriptionListOptions
        {
            Customer = customerId,
            Status = "all",
            Limit = MAX_SUBSCRIPTIONS_PER_USER
        };
        var existingSubscriptions = await subscriptionService.ListAsync(option, null, cancellationToken);

        return existingSubscriptions.Data.Any(sub =>
            (sub.Status == "active" || sub.Status == "trialing") &&
            sub.Items.Data.Any(item => item.Price.Id == priceId));
    }

    private async Task<Session> CreateCheckoutSession(string customerId, string priceId, CancellationToken cancellationToken)
    {
        var returnUrl = _stripeOptions.ReturnUrl;

        var successUrl = $"{returnUrl}?status=success";
        var cancelUrl = $"{returnUrl}?status=cancel";
        var sessionCreateOptions = new SessionCreateOptions
        {
            Mode = "subscription",
            Customer = customerId,
            LineItems =
            [
                new SessionLineItemOptions
                {
                    Price = priceId,
                    Quantity = 1,
                },
            ],
            SuccessUrl = successUrl,
            CancelUrl = cancelUrl
        };

        var sessionService = new SessionService(stripeClient);
        return await sessionService.CreateAsync(sessionCreateOptions, null, cancellationToken);
    }
}
