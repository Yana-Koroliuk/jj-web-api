using JAM.Application.Abstractions.Messaging;
using JAM.Application.DTOs;
using JAM.Application.Subscriptions.Create;
using JAM.Application.Subscriptions.Get;
using JAM.Application.Subscriptions.GetPlans;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

public class SubscriptionsController(
    IQueryHandler<GetAvailablePlansQuery, List<PlanDto>> getPlansHandler,
    IQueryHandler<GetSubscriptionsQuery, List<SubscriptionDto>> getAllHandler,
    ICommandHandler<CreateCheckoutSessionCommand, SessionDto> createCheckoutSessionHandler,
    ICommandHandler<CreateCustomerPortalSessionCommand, SessionDto> createCustomerPortalSessionHandler) : ApiController
{
    [HttpGet("plans")]
    public async Task<IActionResult> GetPlans(CancellationToken cancellationToken)
    {
        var result = await getPlansHandler.Handle(new GetAvailablePlansQuery(), cancellationToken);
        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await getAllHandler.Handle(new GetSubscriptionsQuery(), cancellationToken);
        return Ok(result);
    }

    [HttpPost("create-checkout-session")]
    public async Task<IActionResult> CreateCheckoutSession([FromBody] CreateCheckoutSessionCommand command, CancellationToken cancellationToken)
    {
        var result = await createCheckoutSessionHandler.Handle(command, cancellationToken);
        return Ok(result);
    }

    [HttpPost("create-customer-portal-session")]
    public async Task<IActionResult> CreateCustomerPortalSession([FromBody] CreateCustomerPortalSessionCommand command, CancellationToken cancellationToken)
    {
        var result = await createCustomerPortalSessionHandler.Handle(command, cancellationToken);
        return Ok(result);
    }
}
