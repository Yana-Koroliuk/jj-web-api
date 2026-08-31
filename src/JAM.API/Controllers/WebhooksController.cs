using JAM.Application.Commands.Webhooks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

[AllowAnonymous]
public class WebhooksController : ApiController
{
    [HttpPost("stripe")]
    public async Task<IActionResult> StripeWebhook(CancellationToken cancellationToken)
    {
        var webhookPayload = await new StreamReader(Request.Body).ReadToEndAsync(cancellationToken);
        var stripeSignature = Request.Headers["Stripe-Signature"];

        await Mediator.Send(new ProcessStripeWebhookCommand(webhookPayload, stripeSignature), cancellationToken);

        return Ok();
    }
}
