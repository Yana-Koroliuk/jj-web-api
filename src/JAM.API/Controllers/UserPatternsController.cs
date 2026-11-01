using JAM.Application.Abstractions.Messaging;
using JAM.Application.DTOs;
using JAM.Application.UserPatterns.Get;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

public class UserPatternsController(
    IQueryHandler<GetUserPatternsQuery, List<UserPatternDto>> getAllHandler) : ApiController
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await getAllHandler.Handle(new GetUserPatternsQuery(), cancellationToken);
        return Ok(result);
    }
}
