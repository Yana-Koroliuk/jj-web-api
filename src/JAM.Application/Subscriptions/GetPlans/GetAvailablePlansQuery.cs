using JAM.Application.Abstractions.Messaging;
using JAM.Application.DTOs;
using Stripe;

namespace JAM.Application.Subscriptions.GetPlans;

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

        var plans = prices.Select(p => new PlanDto(p.Id, p.Product.Name, p.Product.Description, p.UnitAmount ?? 0, p.Currency, p.Recurring.Interval)).ToList();

        return plans;
    }
}
