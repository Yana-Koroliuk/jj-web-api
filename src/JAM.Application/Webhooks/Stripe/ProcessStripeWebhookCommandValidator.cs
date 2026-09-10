using FluentValidation;

namespace JAM.Application.Webhooks.Stripe;

public class ProcessStripeWebhookCommandValidator : AbstractValidator<ProcessStripeWebhookCommand>
{
    public ProcessStripeWebhookCommandValidator()
    {
        RuleFor(x => x.WebhookPayload).NotNull().NotEmpty();

        RuleFor(x => x.StripeSignature).NotNull().NotEmpty();
    }
}
