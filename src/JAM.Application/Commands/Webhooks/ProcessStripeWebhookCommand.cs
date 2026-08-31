using JAM.Application.Exceptions;
using MediatR;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Stripe;
using Stripe.Checkout;

namespace JAM.Application.Commands.Webhooks;

public record ProcessStripeWebhookCommand(string WebhookPayload, string? StripeSignature) : IRequest;

public class ProcessStripeWebhookCommandHandler(IConfiguration configuration, ILogger<ProcessStripeWebhookCommandHandler> logger) : IRequestHandler<ProcessStripeWebhookCommand>
{
    public async Task Handle(ProcessStripeWebhookCommand request, CancellationToken cancellationToken)
    {
        var webhookSecret = configuration["Stripe:WebhookSecret"];

        Event stripeEvent;

        try
        {
            stripeEvent = EventUtility.ConstructEvent(request.WebhookPayload, request.StripeSignature, webhookSecret);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to validate Stripe webhook signature.");
            throw new BadRequestException("Failed to validate Stripe webhook signature.");
        }

        logger.LogInformation("Webhook notification with type: {EventType} found for {EventId}.", stripeEvent.Type, stripeEvent.Id);

        try
        {
            if (stripeEvent.Type == EventTypes.CheckoutSessionCompleted)
            {
                if (stripeEvent.Data.Object is Session session)
                {
                    logger.LogInformation("Checkout session completed: Session ID={SessionId}, Customer ID={CustomerId}.",
                        session.Id, session.CustomerId);
                }
            }
            else if (stripeEvent.Type == EventTypes.CustomerSubscriptionCreated)
            {
                if (stripeEvent.Data.Object is Subscription subscription)
                {
                    logger.LogInformation("Subscription created: Subscription ID={SubscriptionId}, Customer ID={CustomerId}, Status={Status}.",
                        subscription.Id, subscription.CustomerId, subscription.Status);
                }
            }
            else if (stripeEvent.Type == EventTypes.CustomerSubscriptionUpdated)
            {
                if (stripeEvent.Data.Object is Subscription subscription)
                {
                    logger.LogInformation("Subscription updated: Subscription ID={SubscriptionId}, Customer ID={CustomerId}, Status={Status}.",
                        subscription.Id, subscription.CustomerId, subscription.Status);
                }
            }
            else if (stripeEvent.Type == EventTypes.CustomerSubscriptionDeleted)
            {
                if (stripeEvent.Data.Object is Subscription subscription)
                {
                    logger.LogInformation("Subscription deleted: Subscription ID={SubscriptionId}, Customer ID={CustomerId}, Status={Status}.",
                        subscription.Id, subscription.CustomerId, subscription.Status);
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing Stripe webhook event.");
        }
    }
}
