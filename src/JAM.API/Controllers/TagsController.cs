using JAM.Application.Commands.Tags.Create;
using JAM.Application.Commands.Tags.Delete;
using JAM.Application.Commands.Tags.Update;
using JAM.Application.Queries.Tag.GetAll;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

public class TagsController : ApiController
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTagCommand command, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(command, cancellationToken);

        return Ok(result);
    }

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateTagCommand command, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(command, cancellationToken);

        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAllByUser(CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GettAllTagsByUserQuery(), cancellationToken);

        return Ok(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken cancellationToken)
    {
        await Mediator.Send(new DeleteTagCommand(id), cancellationToken);

        return NoContent();
    }

}
