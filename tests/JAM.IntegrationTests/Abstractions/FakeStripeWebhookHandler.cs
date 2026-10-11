using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Stripe.Webhooks;

namespace JAM.IntegrationTests.Abstractions;

internal sealed class FakeStripeWebhookHandler : ICommandHandler<ProcessStripeWebhookCommand>
{
    public Task Handle(ProcessStripeWebhookCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.WebhookPayload))
        {
            throw new BadRequestException("Webhook payload is required.");
        }

        if (string.IsNullOrWhiteSpace(command.StripeSignature) || command.StripeSignature != "valid_signature")
        {
            throw new BadRequestException("Failed to validate Stripe webhook signature.");
        }

        return Task.CompletedTask;
    }
}
