using JAM.Application.DTOs;
using JAM.Application.Exceptions;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Stripe;
using Stripe.BillingPortal;

namespace JAM.Application.Commands.Subscriptions.Create;

public record CreateCustomerPortalSessionCommand() : IRequest<SessionDto>;

public class CreateCustomerPortalSessionCommandHandler(IApplicationDbContext context, IUserContext userContext,
    IConfiguration configuration, IStripeClient stripeClient) : IRequestHandler<CreateCustomerPortalSessionCommand, SessionDto>
{
    public async Task<SessionDto> Handle(CreateCustomerPortalSessionCommand request, CancellationToken cancellationToken)
    {
        var userId = userContext.UserId;

        var stripeMapping = await context.StripeMappings.FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        if (stripeMapping is null)
        {
            throw new NotFoundException($"Stripe mapping for user ID '{userId}' was not found.");
        }

        var returnUrl = configuration["Stripe:ReturnUrl"] ?? throw new InvalidOperationException("ReturnUrl configuration is missing.");

        var sessionCreateOptions = new SessionCreateOptions
        {
            Customer = stripeMapping.CustomerId,
            ReturnUrl = returnUrl,
        };

        var sessionService = new SessionService(stripeClient);
        var session = await sessionService.CreateAsync(sessionCreateOptions, cancellationToken: cancellationToken);

        return new SessionDto(session.Id, session.Url);
    }
}
