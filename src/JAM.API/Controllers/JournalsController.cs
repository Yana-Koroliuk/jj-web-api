using JAM.Application.Commands.Journals.Create;
using JAM.Application.Commands.Journals.Delete;
using JAM.Application.Commands.Journals.Update;
using JAM.Application.Queries.Journals.GetAll;
using JAM.Application.Queries.Journals.GetById;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

public class JournalsController : ApiController
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateJournalCommand command, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(command, cancellationToken);

        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetAllJournalsQuery(), cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetJournalByIdQuery(id), cancellationToken);

        return Ok(result);
    }

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateJournalCommand command, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(command, cancellationToken);

        return Ok(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken cancellationToken)
    {
        await Mediator.Send(new DeleteJournalCommand(id), cancellationToken);

        return NoContent();
    }
}
