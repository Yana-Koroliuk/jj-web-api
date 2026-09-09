using JAM.Application.Abstractions.Messaging;
using JAM.Application.DTOs;
using JAM.Application.Tags.Create;
using JAM.Application.Tags.Delete;
using JAM.Application.Tags.Get;
using JAM.Application.Tags.Update;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

public class TagsController(
    ICommandHandler<CreateTagCommand, int> createHandler,
    IQueryHandler<GetTagsQuery, List<TagDto>> getAllHandler,
    ICommandHandler<UpdateTagCommand, int> updateHandler,
    ICommandHandler<DeleteTagCommand> deleteHandler) : ApiController
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTagCommand command, CancellationToken cancellationToken)
    {
        var result = await createHandler.Handle(command, cancellationToken);
        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await getAllHandler.Handle(new GetTagsQuery(), cancellationToken);
        return Ok(result);
    }

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateTagCommand command, CancellationToken cancellationToken)
    {
        var result = await updateHandler.Handle(command, cancellationToken);
        return Ok(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken cancellationToken)
    {
        await deleteHandler.Handle(new DeleteTagCommand(id), cancellationToken);
        return NoContent();
    }
}
