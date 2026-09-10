using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using JAM.Application.Subscriptions.GetFeatures;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace JAM.API.Attributes;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public class RequiresFeatureAttribute : TypeFilterAttribute
{
    public RequiresFeatureAttribute(params string[] requiredFeatures)
        : base(typeof(RequiresFeatureFilter))
    {
        Arguments = [requiredFeatures];
    }

    private class RequiresFeatureFilter(
        IUserContext userContext,
        IQueryHandler<GetSubscriptionFeaturesQuery, SubscriptionFeaturesDto> queryHandler,
        string[] requiredFeatures) : IAsyncAuthorizationFilter
    {
        public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
        {
            if (!userContext.IsAuthenticated)
            {
                context.Result = new UnauthorizedResult();
                return;
            }

            var subscriptionFeatures = await queryHandler
                .Handle(new GetSubscriptionFeaturesQuery(),
                        context.HttpContext.RequestAborted);

            if (!requiredFeatures
                    .Any(f => subscriptionFeatures.ActiveFeatures.Contains(f)))
            {
                context.Result = new ForbidResult();
            }
        }
    }
}
