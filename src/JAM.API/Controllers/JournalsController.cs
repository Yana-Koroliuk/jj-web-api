using JAM.API.Attributes;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.DTOs;
using JAM.Application.JournalItems.GetByJournalId;
using JAM.Application.Journals.Create;
using JAM.Application.Journals.Delete;
using JAM.Application.Journals.Get;
using JAM.Application.Journals.GetById;
using JAM.Application.Journals.Update;
using JAM.Application.Journals.UpdateStatus;
using JAM.Application.Tags.GetByJournalId;
using JAM.Domain.Abstractions;
using JAM.Domain.Abstractions.Constants;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

public class JournalsController(
    ICommandHandler<CreateJournalCommand, int> createHandler,
    IQueryHandler<GetJournalsQuery, List<JournalDto>> getAllHandler,
    IQueryHandler<GetJournalByIdQuery, JournalDto?> getByIdHandler,
    IQueryHandler<GetJournalItemsByJournalIdQuery, List<JournalItemDto>> getJournalItemsHandler,
    IQueryHandler<GetTagsByJournalIdQuery, List<TagDto>> getTagsHandler,
    ICommandHandler<UpdateJournalCommand, int> updateHandler,
    ICommandHandler<UpdateJournalStatusCommand, int> updateStatusHandler,
    ICommandHandler<DeleteJournalCommand> deleteHandler) : ApiController
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateJournalCommand command, CancellationToken cancellationToken)
    {
        var result = await createHandler.Handle(command, cancellationToken);
        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await getAllHandler.Handle(new GetJournalsQuery(), cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await getByIdHandler.Handle(new GetJournalByIdQuery(id), cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id}/journal-items")]
    public async Task<IActionResult> GetJournalItems([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await getJournalItemsHandler.Handle(new GetJournalItemsByJournalIdQuery(id), cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id}/tags")]
    public async Task<IActionResult> GetTags([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await getTagsHandler.Handle(new GetTagsByJournalIdQuery(id), cancellationToken);
        return Ok(result);
    }

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateJournalCommand command, CancellationToken cancellationToken)
    {
        var result = await updateHandler.Handle(command, cancellationToken);
        return Ok(result);
    }

    [RequiresFeature(FeatureFlags.ProFeature)]
    [HttpPut("{id}/archive")]
    public async Task<IActionResult> Archive([FromRoute] int id, CancellationToken cancellationToken)
    {
        await updateStatusHandler.Handle(new UpdateJournalStatusCommand(id, EntityStatus.Archived), cancellationToken);
        return NoContent();
    }

    [HttpPut("{id}/restore")]
    public async Task<IActionResult> Restore([FromRoute] int id, CancellationToken cancellationToken)
    {
        await updateStatusHandler.Handle(new UpdateJournalStatusCommand(id, EntityStatus.Active), cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken cancellationToken)
    {
        await deleteHandler.Handle(new DeleteJournalCommand(id), cancellationToken);
        return NoContent();
    }
}
