using JAM.Application.Abstractions.Messaging;
using JAM.Application.Feedback.Create;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

public class FeedbackController(ICommandHandler<CreateFeedbackCommand, int> createHandler) : ApiController
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateFeedbackCommand command, CancellationToken cancellationToken)
    {
        var result = await createHandler.Handle(command, cancellationToken);
        return Ok(result);
    }
}
