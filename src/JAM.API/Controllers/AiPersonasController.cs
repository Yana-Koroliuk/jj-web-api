using JAM.Application.Abstractions.Messaging;
using JAM.Application.AiPersonas.Create;
using JAM.Application.AiPersonas.Delete;
using JAM.Application.AiPersonas.Get;
using JAM.Application.AiPersonas.GetById;
using JAM.Application.AiPersonas.Update;
using JAM.Application.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

public class AiPersonasController(
    ICommandHandler<CreateAiPersonaCommand, int> createHandler,
    IQueryHandler<GetAiPersonasQuery, List<AiPersonaDto>> getAllHandler,
    IQueryHandler<GetAiPersonaByIdQuery, AiPersonaDto> getByIdHandler,
    ICommandHandler<UpdateAiPersonaCommand, int> updateHandler,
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

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateAiPersonaCommand command, CancellationToken cancellationToken)
    {
        var result = await updateHandler.Handle(command, cancellationToken);
        return Ok(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken cancellationToken)
    {
        await deleteHandler.Handle(new DeleteAiPersonaCommand(id), cancellationToken);
        return NoContent();
    }
}
