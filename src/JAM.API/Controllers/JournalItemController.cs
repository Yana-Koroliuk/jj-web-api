using JAM.Application.Commands.JournalItems.Create;
using JAM.Application.Commands.JournalItems.Delete;
using JAM.Application.Commands.JournalItems.Update;
using JAM.Application.Queries.JournalItems;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

public class JournalItemController : ApiController
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateJournalItemCommand command, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(command, cancellationToken);

        return Ok(result);
    }


    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetAllJournalItemsQuery(), cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetByIdJournalItemQuery(id), cancellationToken);

        return Ok(result);
    }

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateJournalItemCommand command, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(command, cancellationToken);

        return Ok(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken cancellationToken)
    {
        await Mediator.Send(new DeleteJournalItemCommand(id), cancellationToken);

        return NoContent();
    }
}
