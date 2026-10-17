using JAM.Application.Abstractions.Messaging;
using JAM.Application.DTOs;
using JAM.Application.Stripe.GetFeatures;
using JAM.Application.Users.GetQuotas;
using JAM.Application.Users.UpdateProfile;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

public class UsersController(
    ICommandHandler<UpdateUserProfileCommand> updateProfileHandler,
    IQueryHandler<GetSubscriptionFeaturesQuery, SubscriptionFeaturesDto> getFeaturesHandler,
    IQueryHandler<GetUserQuotasQuery, UserQuotasDto> getUserQuotasHandler) : ApiController
{
    [HttpPut("profile")]
    public async Task<IActionResult> UpdateProfile([FromBody] UpdateUserProfileCommand command, CancellationToken cancellationToken)
    {
        await updateProfileHandler.Handle(command, cancellationToken);
        return NoContent();
    }

    [HttpGet("features")]
    public async Task<IActionResult> GetFeatures(CancellationToken cancellationToken)
    {
        var result = await getFeaturesHandler.Handle(new GetSubscriptionFeaturesQuery(), cancellationToken);
        return Ok(result);
    }

    [HttpGet("quotas")]
    public async Task<IActionResult> GetQuotas(CancellationToken cancellationToken)
    {
        var result = await getUserQuotasHandler.Handle(new GetUserQuotasQuery(), cancellationToken);
        return Ok(result);
    }
}
