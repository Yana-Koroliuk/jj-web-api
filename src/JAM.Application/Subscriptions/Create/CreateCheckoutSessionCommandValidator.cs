using FluentValidation;

namespace JAM.Application.Subscriptions.Create;

public class CreateCheckoutSessionCommandValidator : AbstractValidator<CreateCheckoutSessionCommand>
{
    public CreateCheckoutSessionCommandValidator()
    {
        RuleFor(x => x.PriceId).NotNull().NotEmpty();
    }
}
