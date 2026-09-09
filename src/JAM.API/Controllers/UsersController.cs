using JAM.Application.Abstractions.Messaging;
using JAM.Application.DTOs;
using JAM.Application.Subscriptions.GetFeatures;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

public class UsersController(IQueryHandler<GetSubscriptionFeaturesQuery, SubscriptionFeaturesDto> getFeaturesHandler) : ApiController
{
    [HttpGet("me")]
    public ActionResult<Dictionary<string, string>> GetUserClaims()
    {
        var claims = User.Claims.ToDictionary(c => c.Type, c => c.Value);
        return Ok(claims);
    }

    [HttpGet("/features")]
    public async Task<IActionResult> GetFeatures(CancellationToken cancellationToken)
    {
        var result = await getFeaturesHandler.Handle(new GetSubscriptionFeaturesQuery(), cancellationToken);
        return Ok(result);
    }
}
