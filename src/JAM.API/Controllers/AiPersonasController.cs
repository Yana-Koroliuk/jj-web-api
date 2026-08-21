using JAM.Application.Commands.AiPersonas.Create;
using JAM.Application.Commands.AiPersonas.Delete;
using JAM.Application.Commands.AiPersonas.Update;
using JAM.Application.Queries.AiPersonas.GetAll;
using JAM.Application.Queries.AiPersonas.GetById;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

public class AiPersonasController : ApiController
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAiPersonaCommand command, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(command, cancellationToken);

        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetAllAiPersonasQuery(), cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetAiPersonaByIdQuery(id), cancellationToken);

        return Ok(result);
    }

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateAiPersonaCommand command, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(command, cancellationToken);

        return Ok(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken cancellationToken)
    {
        await Mediator.Send(new DeleteAiPersonaCommand(id), cancellationToken);

        return NoContent();
    }
}
