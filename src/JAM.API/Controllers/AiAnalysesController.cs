using JAM.Application.Abstractions.Messaging;
using JAM.Application.ActionItems.ConvertRecommendation;
using JAM.Application.AiAnalyses.Create;
using JAM.Application.AiAnalyses.Delete;
using JAM.Application.AiAnalyses.Get;
using JAM.Application.AiAnalyses.GetById;
using JAM.Application.AiAnalyses.SetFavorite;
using JAM.Application.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace JAM.API.Controllers;

public class AiAnalysesController(
    ICommandHandler<CreateAiAnalysisCommand, int> createHandler,
    ICommandHandler<ConvertRecommendationToActionItemCommand, ActionItemDto> convertRecommendationHandler,
    ICommandHandler<SetFavoriteAiAnalysisCommand, int> setFavoriteHandler,
    IQueryHandler<GetAiAnalysesQuery, List<AiAnalysisDto>> getAllHandler,
    IQueryHandler<GetAiAnalysisByIdQuery, AiAnalysisDto> getByIdHandler,
    ICommandHandler<DeleteAiAnalysisCommand> deleteHandler) : ApiController
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAiAnalysisCommand command, CancellationToken cancellationToken)
    {
        var result = await createHandler.Handle(command, cancellationToken);
        return Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var result = await getAllHandler.Handle(new GetAiAnalysesQuery(), cancellationToken);
        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await getByIdHandler.Handle(new GetAiAnalysisByIdQuery(id), cancellationToken);
        return Ok(result);
    }

    [HttpPut("{id}/favorite")]
    public async Task<IActionResult> SetFavorite([FromRoute] int id, CancellationToken cancellationToken)
    {
        var result = await setFavoriteHandler.Handle(new SetFavoriteAiAnalysisCommand(id), cancellationToken);
        return Ok(result);
    }

    [HttpPost("{id}/recommendations/{index}/action-item")]
    public async Task<IActionResult> ConvertRecommendationToActionItem([FromRoute] int id, [FromRoute] int index, CancellationToken cancellationToken)
    {
        var result = await convertRecommendationHandler.Handle(new ConvertRecommendationToActionItemCommand(id, index), cancellationToken);
        return Ok(result);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete([FromRoute] int id, CancellationToken cancellationToken)
    {
        await deleteHandler.Handle(new DeleteAiAnalysisCommand(id), cancellationToken);
        return NoContent();
    }
}
