using JAM.Application.Abstractions.Messaging;
using JAM.Application.AiAnalyses.GetByAiPersonaId;
using JAM.Application.AiPersonas.Create;
using JAM.Application.AiPersonas.Delete;
using JAM.Application.AiPersonas.Get;
using JAM.Application.AiPersonas.GetById;
using JAM.Application.AiPersonas.Update;
using JAM.Application.AiPersonas.UpdateStatus;
using JAM.Application.DTOs;
using JAM.Domain.Entities.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

public class AiPersonasController(
    ICommandHandler<CreateAiPersonaCommand, int> createHandler,
    IQueryHandler<GetAiPersonasQuery, List<AiPersonaDto>> getAllHandler,
    IQueryHandler<GetAiPersonaByIdQuery, AiPersonaDto> getByIdHandler,
    IQueryHandler<GetAiAnalysesByAiPersonaIdQuery, List<AiAnalysisDto>> getAiAnalysesHandler,
    ICommandHandler<UpdateAiPersonaCommand, int> updateHandler,
    ICommandHandler<UpdateAiPersonaStatusCommand, int> updateStatusHandler,
    ICommandHandler<DeleteAiPersonaCommand> deleteHandler) : ApiController
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAiPersonaCommand command, CancellationToken cancellationToken)
    {
        var result = await createHandler.Handle(command, cancellationToken);
        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await getAllHandler.Handle(new GetAiPersonasQuery(), cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await getByIdHandler.Handle(new GetAiPersonaByIdQuery(id), cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id}/ai-analyses")]
    public async Task<IActionResult> GetAiAnalyses([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await getAiAnalysesHandler.Handle(new GetAiAnalysesByAiPersonaIdQuery(id), cancellationToken);
        return Ok(result);
    }

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateAiPersonaCommand command, CancellationToken cancellationToken)
    {
        var result = await updateHandler.Handle(command, cancellationToken);
        return Ok(result);
    }

    [HttpPut("{id}/archive")]
    public async Task<IActionResult> Archive([FromRoute] int id, CancellationToken cancellationToken)
    {
        await updateStatusHandler.Handle(new UpdateAiPersonaStatusCommand(id, EntityStatus.Archived), cancellationToken);
        return NoContent();
    }

    [HttpPut("{id}/restore")]
    public async Task<IActionResult> Restore([FromRoute] int id, CancellationToken cancellationToken)
    {
        await updateStatusHandler.Handle(new UpdateAiPersonaStatusCommand(id, EntityStatus.Active), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken cancellationToken)
    {
        await deleteHandler.Handle(new DeleteAiPersonaCommand(id), cancellationToken);
        return NoContent();
    }
}
