using FluentValidation;
using FluentValidation.Results;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.DTOs;
using JAM.Application.Stripe.CreateSession;
using JAM.Application.Stripe.GetPlans;

namespace JAM.IntegrationTests.Abstractions;

internal sealed class FakeGetAvailablePlansQueryHandler : IQueryHandler<GetAvailablePlansQuery, List<PlanDto>>
{
    public Task<List<PlanDto>> Handle(GetAvailablePlansQuery query, CancellationToken cancellationToken)
    {
        var plans = new List<PlanDto>
        {
            new(
                PriceId: "price_test_basic",
                LookupKey: "basic.monthly",
                Nickname: "Basic Monthly",
                ProductName: "Basic",
                ProductDescription: "Basic plan",
                AmountMinor: 990,
                Currency: "usd",
                Interval: "month",
                IntervalCount: 1),
            new(
                PriceId: "price_test_pro",
                LookupKey: "pro.monthly",
                Nickname: "Pro Monthly",
                ProductName: "Pro",
                ProductDescription: "Pro plan",
                AmountMinor: 1990,
                Currency: "usd",
                Interval: "month",
                IntervalCount: 1),
        };

        return Task.FromResult(plans);
    }
}

internal sealed class FakeCreateCheckoutSessionCommandHandler : ICommandHandler<CreateCheckoutSessionCommand, SessionDto>
{
    public Task<SessionDto> Handle(CreateCheckoutSessionCommand command, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(command.PriceId))
        {
            var failure = new ValidationFailure(nameof(command.PriceId), "'Price Id' must not be empty.");
            throw new ValidationException([failure]);
        }

        return Task.FromResult(new SessionDto("cs_test_checkout", "https://checkout.example/session"));
    }
}

internal sealed class FakeCreateCustomerPortalSessionCommandHandler : ICommandHandler<CreateCustomerPortalSessionCommand, SessionDto>
{
    public Task<SessionDto> Handle(CreateCustomerPortalSessionCommand command, CancellationToken cancellationToken)
    {
        return Task.FromResult(new SessionDto("bps_test_portal", "https://portal.example/session"));
    }
}
