using JAM.Application.Commands.AiAnalyses.Create;
using JAM.Application.Commands.AiAnalyses.Delete;
using JAM.Application.Queries.AiAnalyses.GetAll;
using JAM.Application.Queries.AiAnalyses.GetAllByJournalItemId;
using JAM.Application.Queries.AiAnalyses.GetById;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

public class AiAnalysesController : ApiController
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAiAnalysisCommand command, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(command, cancellationToken);

        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetAllAiAnalysesQuery(), cancellationToken);

        return Ok(result);
    }

    [HttpGet("journal-item/{journalItemId}")]
    public async Task<IActionResult> GetAllByJournalItemId([FromRoute] int journalItemId, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetAllAiAnalysesByJournalItemIdQuery(journalItemId), cancellationToken);

        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await Mediator.Send(new GetAiAnalysisByIdQuery(id), cancellationToken);

        return Ok(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken cancellationToken)
    {
        await Mediator.Send(new DeleteAiAnalysisCommand(id), cancellationToken);

        return NoContent();
    }
}
