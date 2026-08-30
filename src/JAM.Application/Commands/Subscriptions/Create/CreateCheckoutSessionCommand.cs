using JAM.Application.DTOs;
using JAM.Application.Interfaces;
using JAM.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Stripe;
using Stripe.Checkout;

namespace JAM.Application.Commands.Subscriptions.Create;

public record CreateCheckoutSessionCommand(string PriceId) : IRequest<SessionDto>;

public class CreateCheckoutSessionCommandHandler(IApplicationDbContext context, IUserContext userContext,
    IConfiguration configuration, IStripeClient stripeClient, CustomerService customerService) : IRequestHandler<CreateCheckoutSessionCommand, SessionDto>
{
    public async Task<SessionDto> Handle(CreateCheckoutSessionCommand request, CancellationToken cancellationToken)
    {
        var userId = userContext.UserId;
        var email = userContext.Email;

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

        var returnUrl = configuration["Stripe:ReturnUrl"] ?? throw new InvalidOperationException("ReturnUrl configuration is missing.");

        var successUrl = $"{returnUrl}?status=success";
        var cancelUrl = $"{returnUrl}?status=cancel";

        var sessionCreateOptions = new SessionCreateOptions
        {
            Mode = "subscription",
            Customer = stripeMapping.CustomerId,
            LineItems =
            [
                new SessionLineItemOptions
                {
                    Price = request.PriceId,
                    Quantity = 1,
                },
            ],
            SuccessUrl = successUrl,
            CancelUrl = cancelUrl
        };

        var sessionService = new SessionService(stripeClient);
        var session = await sessionService.CreateAsync(sessionCreateOptions, null, cancellationToken);

        return new SessionDto(session.Id, session.Url);
    }
}
