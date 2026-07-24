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
}
