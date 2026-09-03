using JAM.API.Attributes;
using JAM.Application.Queries.Subscriptions;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

public class UsersController : ApiController
{
    [HttpGet("me")]
    public ActionResult<Dictionary<string, string>> GetUserClaims()
    {
        var claims = User.Claims.ToDictionary(c => c.Type, c => c.Value);

        return Ok(claims);
    }

    [HttpGet("/features")]
    public async Task<IActionResult> GetSubscriptionFeaturesForUser(CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetSubscriptionFeaturesForUser(), cancellationToken);

        return Ok(result);

    }

    [HttpGet("requires-feature1")]
    [RequiresFeature("feature1")]
    public IActionResult TestFeatureAccess()
    {
        return Ok("Access granted. You have feature1.");
    }

    [HttpGet("requires-feature-1-or-2")]
    [RequiresFeature("feature1", "feature2")]
    public IActionResult TestFeatureMultipleAccess()
    {
        return Ok("Access granted. You have feature1 or feature2.");
    }

}
