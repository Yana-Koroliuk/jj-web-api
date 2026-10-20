using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Configuration;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.BillingPortal;

namespace JAM.Application.Stripe.CreateSession;

public record CreateCustomerPortalSessionCommand() : ICommand<SessionDto>;

public class CreateCustomerPortalSessionCommandHandler(IApplicationDbContext context, IUserContext userContext,
    IOptions<StripeOptions> stripeOptions, IStripeClient stripeClient) : ICommandHandler<CreateCustomerPortalSessionCommand, SessionDto>
{
    private readonly StripeOptions _stripeOptions = stripeOptions.Value;

    public async Task<SessionDto> Handle(CreateCustomerPortalSessionCommand request, CancellationToken cancellationToken)
    {
        var userId = userContext.UserId;

        var stripeMapping = await context.StripeMappings.FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        if (stripeMapping is null)
        {
            throw new NotFoundException($"Stripe mapping for user ID '{userId}' was not found.");
        }

        var returnUrl = _stripeOptions.ReturnUrl;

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
