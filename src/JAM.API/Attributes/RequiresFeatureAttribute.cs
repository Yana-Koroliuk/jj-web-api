using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using JAM.Application.Queries.Subscriptions;
using JAM.Application.Interfaces;

namespace JAM.API.Attributes;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public class RequiresFeatureAttribute(params string[] requiredFeatures) : Attribute, IAsyncAuthorizationFilter
{
    private readonly string[] _requiredFeatures = requiredFeatures;

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var serviceProvider = context.HttpContext.RequestServices;
        var mediator = serviceProvider.GetRequiredService<IMediator>();
        var userContext = serviceProvider.GetRequiredService<IUserContext>();

        if (!userContext.IsAuthenticated)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        var subscriptionFeatures = await mediator.Send(new GetSubscriptionFeaturesForUser());
        var isAccessAllowed = _requiredFeatures.Any(feature => subscriptionFeatures.ActiveFeatures.Contains(feature));

        if (!isAccessAllowed)
        {
            context.Result = new ForbidResult();
        }
    }
}
