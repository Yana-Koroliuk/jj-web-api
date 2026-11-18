using JAM.API.RateLimiting;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.ActionItems.GetByJournalItemId;
using JAM.Application.AiAnalyses.GetByJournalItemId;
using JAM.Application.DTOs;
using JAM.Application.JournalItems.Create;
using JAM.Application.JournalItems.Delete;
using JAM.Application.JournalItems.Get;
using JAM.Application.JournalItems.GetById;
using JAM.Application.JournalItems.UpdateContent;
using JAM.Application.JournalItems.UpdateMetadata;
using JAM.Application.UserPatterns.Create;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace JAM.API.Controllers;

public class JournalItemsController(
    ICommandHandler<CreateJournalItemCommand, int> createHandler,
    IQueryHandler<GetJournalItemsQuery, List<JournalItemDto>> getAllHandler,
    IQueryHandler<GetJournalItemByIdQuery, JournalItemDto> getByIdHandler,
    IQueryHandler<GetAiAnalysesByJournalItemIdQuery, List<AiAnalysisDto>> getAiAnalysesHandler,
    IQueryHandler<GetActionItemsByJournalItemIdQuery, List<ActionItemDto>> getActionItemsHandler,
    ICommandHandler<CreateUserPatternsCommand, int> createUserPatternsHandler,
    ICommandHandler<UpdateJournalItemContentCommand, int> updateContentHandler,
    ICommandHandler<UpdateJournalItemMetadataCommand, int> updateMetadataHandler,
    ICommandHandler<DeleteJournalItemCommand> deleteHandler) : ApiController
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateJournalItemCommand command, CancellationToken cancellationToken)
    {
        var result = await createHandler.Handle(command, cancellationToken);
        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? journalId, [FromQuery] string? query, [FromQuery] int[]? tagIds,
        [FromQuery] int[]? moods, CancellationToken cancellationToken)
    {
        var result = await getAllHandler.Handle(new GetJournalItemsQuery(journalId, query, tagIds, moods), cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await getByIdHandler.Handle(new GetJournalItemByIdQuery(id), cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id}/ai-analyses")]
    public async Task<IActionResult> GetAiAnalyses([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await getAiAnalysesHandler.Handle(new GetAiAnalysesByJournalItemIdQuery(id), cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id}/action-items")]
    public async Task<IActionResult> GetActionItems([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await getActionItemsHandler.Handle(new GetActionItemsByJournalItemIdQuery(id), cancellationToken);
        return Ok(result);
    }

    [EnableRateLimiting(RateLimitingPolicyNames.AiWrite)]
    [HttpPost("{id}/user-patterns")]
    public async Task<IActionResult> CreateUserPatterns([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await createUserPatternsHandler.Handle(new CreateUserPatternsCommand(id), cancellationToken);
        return Ok(result);
    }

    [HttpPut("content")]
    public async Task<IActionResult> UpdateContent([FromBody] UpdateJournalItemContentCommand command, CancellationToken cancellationToken)
    {
        var result = await updateContentHandler.Handle(command, cancellationToken);
        return Ok(result);
    }

    [HttpPut("metadata")]
    public async Task<IActionResult> UpdateMetadata([FromBody] UpdateJournalItemMetadataCommand command, CancellationToken cancellationToken)
    {
        var result = await updateMetadataHandler.Handle(command, cancellationToken);
        return Ok(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken cancellationToken)
    {
        await deleteHandler.Handle(new DeleteJournalItemCommand(id), cancellationToken);
        return NoContent();
    }
}
