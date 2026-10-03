using JAM.Application.Abstractions.Messaging;
using JAM.Application.DTOs;
using Stripe;

namespace JAM.Application.Stripe.GetPlans;

public record GetAvailablePlansQuery() : IQuery<List<PlanDto>>;

public class GetAvailablePlansQueryHandler(PriceService priceService) : IQueryHandler<GetAvailablePlansQuery, List<PlanDto>>
{
    public async Task<List<PlanDto>> Handle(GetAvailablePlansQuery request, CancellationToken cancellationToken)
    {
        var options = new PriceListOptions
        {
            Expand = ["data.product"],
            Active = true,
            Type = "recurring"
        };

        var prices = await priceService.ListAsync(options, null, cancellationToken);

        var plans = prices.Select(p =>
        {
            var product = p.Product;

            return new PlanDto(
                PriceId: p.Id,
                LookupKey: p.LookupKey,
                Nickname: p.Nickname,
                ProductName: product.Name,
                ProductDescription: product.Description,
                AmountMinor: p.UnitAmount ?? 0,
                Currency: p.Currency,
                Interval: p.Recurring.Interval,
                IntervalCount: p.Recurring.IntervalCount
            );
        })
        .ToList();

        return plans;
    }
}
