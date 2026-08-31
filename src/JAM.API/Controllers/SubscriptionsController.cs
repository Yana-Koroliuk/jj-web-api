using JAM.Application.Commands.Subscriptions.Create;
using JAM.Application.Queries.Subscriptions;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

public class SubscriptionsController : ApiController
{
    [HttpGet("plans")]
    public async Task<IActionResult> GetPlans(CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetAvailablePlansQuery(), cancellationToken);

        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetAllSubscriptionsQuery(), cancellationToken);

        return Ok(result);
    }

    [HttpPost("create-checkout-session")]
    public async Task<IActionResult> CreateCheckoutSession([FromBody] CreateCheckoutSessionCommand command, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(command, cancellationToken);

        return Ok(result);
    }

    [HttpPost("create-customer-portal-session")]
    public async Task<IActionResult> CreateCustomerPortalSession([FromBody] CreateCustomerPortalSessionCommand command, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(command, cancellationToken);

        return Ok(result);
    }
}
