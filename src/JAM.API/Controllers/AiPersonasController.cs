using JAM.API.Attributes;
using JAM.Application.Abstractions.Common;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.AiAnalyses.GetByAiPersonaId;
using JAM.Application.AiPersonas.Adopt;
using JAM.Application.AiPersonas.Create;
using JAM.Application.AiPersonas.CreatePublic;
using JAM.Application.AiPersonas.Delete;
using JAM.Application.AiPersonas.DeletePublic;
using JAM.Application.AiPersonas.Get;
using JAM.Application.AiPersonas.GetById;
using JAM.Application.AiPersonas.GetPublic;
using JAM.Application.AiPersonas.Update;
using JAM.Application.AiPersonas.UpdatePublic;
using JAM.Application.AiPersonas.UpdateStatus;
using JAM.Application.DTOs;
using JAM.Domain.Abstractions;
using JAM.Domain.Abstractions.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

public class AiPersonasController(
    ICommandHandler<CreateAiPersonaCommand, int> createHandler,
    ICommandHandler<CreatePublicAiPersonaCommand, int> createPublicHandler,
    IQueryHandler<GetAiPersonasQuery, List<AiPersonaDto>> getAllHandler,
    IQueryHandler<GetAiPersonaByIdQuery, AiPersonaDto> getByIdHandler,
    IQueryHandler<GetPublicAiPersonasQuery, PagedResult<AiPersonaDto>> getPublicHandler,
    IQueryHandler<GetAiAnalysesByAiPersonaIdQuery, List<AiAnalysisDto>> getAiAnalysesHandler,
    ICommandHandler<UpdateAiPersonaCommand, int> updateHandler,
    ICommandHandler<UpdatePublicAiPersonaCommand, int> updatePublicHandler,
    ICommandHandler<UpdateAiPersonaStatusCommand, int> updateStatusHandler,
    ICommandHandler<AdoptAiPersonaCommand, int> adoptHandler,
    ICommandHandler<DeleteAiPersonaCommand> deleteHandler,
    ICommandHandler<DeletePublicAiPersonaCommand> deletePublicHandler) : ApiController
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAiPersonaCommand command, CancellationToken cancellationToken)
    {
        var result = await createHandler.Handle(command, cancellationToken);
        return Ok(result);
    }

    [Authorize(Roles = "admin")]
    [HttpPost("public")]
    public async Task<IActionResult> CreatePublic([FromBody] CreatePublicAiPersonaCommand command, CancellationToken cancellationToken)
    {
        var result = await createPublicHandler.Handle(command, cancellationToken);
        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? status, CancellationToken cancellationToken)
    {
        var result = await getAllHandler.Handle(new GetAiPersonasQuery(status), cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await getByIdHandler.Handle(new GetAiPersonaByIdQuery(id), cancellationToken);
        return Ok(result);
    }

    [HttpGet("public")]
    public async Task<IActionResult> GetPublic([FromQuery] int page, [FromQuery] int pageSize, [FromQuery] string? query, [FromQuery] string? type,
        [FromQuery] string? sort, [FromQuery] string? order, CancellationToken cancellationToken)
    {
        var result = await getPublicHandler.Handle(new GetPublicAiPersonasQuery(page, pageSize, query, type, sort, order), cancellationToken);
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

    [Authorize(Roles = "admin")]
    [HttpPut("public")]
    public async Task<IActionResult> UpdatePublic([FromBody] UpdatePublicAiPersonaCommand command, CancellationToken cancellationToken)
    {
        var result = await updatePublicHandler.Handle(command, cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id}/adopt")]
    public async Task<IActionResult> Adopt([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await adoptHandler.Handle(new AdoptAiPersonaCommand(id), cancellationToken);
        return Ok(result);
    }

    [RequiresFeature(FeatureFlags.ProFeature)]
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

    [Authorize(Roles = "admin")]
    [HttpDelete("public/{id}")]
    public async Task<IActionResult> DeletePublic([FromRoute] int id, CancellationToken cancellationToken)
    {
        await deletePublicHandler.Handle(new DeletePublicAiPersonaCommand(id), cancellationToken);
        return NoContent();
    }
}
