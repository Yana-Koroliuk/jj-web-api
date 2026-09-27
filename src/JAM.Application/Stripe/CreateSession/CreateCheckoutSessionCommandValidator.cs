using FluentValidation;

namespace JAM.Application.Stripe.CreateSession;

public class CreateCheckoutSessionCommandValidator : AbstractValidator<CreateCheckoutSessionCommand>
{
    public CreateCheckoutSessionCommandValidator()
    {
        RuleFor(x => x.PriceId).NotNull().NotEmpty();
    }
}
