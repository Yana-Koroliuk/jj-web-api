using JAM.Application.Abstractions.Messaging;
using JAM.Application.ActionItems.Delete;
using JAM.Application.ActionItems.Get;
using JAM.Application.ActionItems.GetById;
using JAM.Application.ActionItems.SetCompletion;
using JAM.Application.ActionItems.Update;
using JAM.Application.ActionItems.UpdateStatus;
using JAM.Application.DTOs;
using JAM.Domain.Abstractions;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

public class ActionItemsController(
    IQueryHandler<GetActionItemsQuery, List<ActionItemDto>> getAllHandler,
    IQueryHandler<GetActionItemByIdQuery, ActionItemDto> getByIdHandler,
    ICommandHandler<UpdateActionItemCommand, int> updateHandler,
    ICommandHandler<UpdateActionItemStatusCommand, int> updateStatusHandler,
    ICommandHandler<SetActionItemCompletionCommand, int> setCompletionHandler,
    ICommandHandler<DeleteActionItemCommand> deleteHandler) : ApiController
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] bool? isCompleted, [FromQuery] int? journalItemId, CancellationToken cancellationToken)
    {
        var result = await getAllHandler.Handle(new GetActionItemsQuery(isCompleted, journalItemId), cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await getByIdHandler.Handle(new GetActionItemByIdQuery(id), cancellationToken);
        return Ok(result);
    }

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateActionItemCommand command, CancellationToken cancellationToken)
    {
        var result = await updateHandler.Handle(command, cancellationToken);
        return Ok(result);
    }

    [HttpPatch("{id}/completion")]
    public async Task<IActionResult> SetCompletion([FromRoute] int id, [FromBody] SetActionItemCompletionCommand command, CancellationToken cancellationToken)
    {
        var result = await setCompletionHandler.Handle(new SetActionItemCompletionCommand(id, command.IsCompleted), cancellationToken);
        return Ok(result);
    }

    [HttpPut("{id}/archive")]
    public async Task<IActionResult> Archive([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await updateStatusHandler.Handle(new UpdateActionItemStatusCommand(id, EntityStatus.Archived), cancellationToken);
        return Ok(result);
    }

    [HttpPut("{id}/restore")]
    public async Task<IActionResult> Restore([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await updateStatusHandler.Handle(new UpdateActionItemStatusCommand(id, EntityStatus.Active), cancellationToken);
        return Ok(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken cancellationToken)
    {
        await deleteHandler.Handle(new DeleteActionItemCommand(id), cancellationToken);
        return NoContent();
    }
}
