using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Stripe;
using Stripe.Checkout;
using Stripe.Entitlements;

namespace JAM.Application.Webhooks.Stripe;

public record ProcessStripeWebhookCommand(string WebhookPayload, string? StripeSignature) : ICommand;

public class ProcessStripeWebhookCommandHandler(IApplicationDbContext context, IConfiguration configuration, ILogger<ProcessStripeWebhookCommandHandler> logger) : ICommandHandler<ProcessStripeWebhookCommand>
{
    private static readonly int MAX_FEATUERS_PER_SUBSCRIPTION = 20;

    private readonly ActiveEntitlementService _activeEntitlementService = new();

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
            else if (stripeEvent.Type == EventTypes.EntitlementsActiveEntitlementSummaryUpdated)
            {
                if (stripeEvent.Data.Object is ActiveEntitlementSummary activeEntitlementSummary)
                {
                    await UpdateActiveSubscriptionFeatures(activeEntitlementSummary, cancellationToken);
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing Stripe webhook event.");
        }
    }

    private async Task UpdateActiveSubscriptionFeatures(ActiveEntitlementSummary activeEntitlementSummary, CancellationToken cancellationToken)
    {
        var customerId = activeEntitlementSummary.Customer;
        logger.LogInformation("Received event to update active entitlements: CustomerId={CustomerId}", customerId);

        var stripeMapping = await context.StripeMappings
            .Include(sm => sm.Features)
            .FirstOrDefaultAsync(sm => sm.CustomerId == customerId, cancellationToken);

        if (stripeMapping == null)
        {
            logger.LogWarning("No stripe mapping found for CustomerId={CustomerId}", customerId);
            return;
        }

        var options = new ActiveEntitlementListOptions
        {
            Customer = customerId,
            Limit = MAX_FEATUERS_PER_SUBSCRIPTION
        };

        var activeEntitlements = new List<ActiveEntitlement>();
        await foreach (var entitlement in _activeEntitlementService.ListAutoPagingAsync(options, null, cancellationToken))
        {
            activeEntitlements.Add(entitlement);
        }

        var featureNames = activeEntitlements
            .Select(e => e.LookupKey)
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct()
            .ToList();

        var existingFeatures = await context.Features
            .Where(f => featureNames.Contains(f.Name))
            .ToListAsync(cancellationToken);

        var existingFeatureNames = existingFeatures
            .Select(f => f.Name)
            .ToHashSet();

        var nonExistingFeatureNames = featureNames.Except(existingFeatureNames).ToList();

        var newFeatures = new List<Domain.Entities.Feature>();

        if (nonExistingFeatureNames.Count != 0)
        {
            newFeatures = nonExistingFeatureNames
                .Select(s => new Domain.Entities.Feature { Name = s })
                .ToList();

            await context.Features.AddRangeAsync(newFeatures, cancellationToken);
            await context.SaveChangesAsync(cancellationToken);
        }

        var allFeatures = existingFeatures.Concat(newFeatures).ToList();

        var currentFeatureNames = stripeMapping.Features.Select(f => f.Name).ToHashSet();
        var newFeatureNamesSet = allFeatures.Select(f => f.Name).ToHashSet();

        if (currentFeatureNames.SetEquals(newFeatureNamesSet))
        {
            logger.LogInformation("No feature changes detected for CustomerId={CustomerId}", customerId);
            return;
        }

        stripeMapping.Features.Clear();
        foreach (var feature in allFeatures)
        {
            stripeMapping.Features.Add(feature);
        }

        await context.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Updated features for CustomerId={CustomerId}: {Features}", customerId, string.Join(", ", featureNames));
    }
}
