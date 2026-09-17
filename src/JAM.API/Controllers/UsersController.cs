using JAM.Application.Abstractions.Messaging;
using JAM.Application.DTOs;
using JAM.Application.Subscriptions.GetFeatures;
using JAM.Application.Users.UpdateProfile;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

public class UsersController(
    ICommandHandler<UpdateUserProfileCommand> updateProfileHandler,
    IQueryHandler<GetSubscriptionFeaturesQuery, SubscriptionFeaturesDto> getFeaturesHandler) : ApiController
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
}
