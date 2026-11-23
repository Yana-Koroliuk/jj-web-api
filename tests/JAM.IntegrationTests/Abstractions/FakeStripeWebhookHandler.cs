using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Stripe.Webhooks;

namespace JAM.IntegrationTests.Abstractions;

internal sealed class FakeStripeWebhookHandlerState
{
    public Exception? ProcessingException { get; set; }

    public void Reset()
    {
        ProcessingException = null;
    }
}

internal sealed class FakeStripeWebhookHandler(FakeStripeWebhookHandlerState state) : ICommandHandler<ProcessStripeWebhookCommand>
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

        if (state.ProcessingException is not null)
        {
            throw state.ProcessingException;
        }

        return Task.CompletedTask;
    }
}
