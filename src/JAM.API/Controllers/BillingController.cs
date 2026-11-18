using JAM.API.RateLimiting;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.DTOs;
using JAM.Application.Stripe.CreateSession;
using JAM.Application.Stripe.GetPlans;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace JAM.API.Controllers;

public class BillingController(
    IQueryHandler<GetAvailablePlansQuery, List<PlanDto>> getPlansHandler,
    ICommandHandler<CreateCheckoutSessionCommand, SessionDto> createCheckoutSessionHandler,
    ICommandHandler<CreateCustomerPortalSessionCommand, SessionDto> createCustomerPortalSessionHandler) : ApiController
{
    [AllowAnonymous]
    [HttpGet("plans")]
    public async Task<IActionResult> GetPlans(CancellationToken cancellationToken)
    {
        var result = await getPlansHandler.Handle(new GetAvailablePlansQuery(), cancellationToken);
        return Ok(result);
    }

    [EnableRateLimiting(RateLimitingPolicyNames.BillingWrite)]
    [HttpPost("checkout-session")]
    public async Task<IActionResult> CreateCheckoutSession([FromBody] CreateCheckoutSessionCommand command, CancellationToken cancellationToken)
    {
        var result = await createCheckoutSessionHandler.Handle(command, cancellationToken);
        return Ok(result);
    }

    [EnableRateLimiting(RateLimitingPolicyNames.BillingWrite)]
    [HttpPost("customer-portal-session")]
    public async Task<IActionResult> CreateCustomerPortalSession([FromBody] CreateCustomerPortalSessionCommand command, CancellationToken cancellationToken)
    {
        var result = await createCustomerPortalSessionHandler.Handle(command, cancellationToken);
        return Ok(result);
    }
}
