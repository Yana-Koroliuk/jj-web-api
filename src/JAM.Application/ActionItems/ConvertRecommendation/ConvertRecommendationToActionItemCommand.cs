using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.AiAnalyses.Create.Analyses;
using JAM.Application.DTOs;
using JAM.Domain.ActionItems;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.ActionItems.ConvertRecommendation;

public record ConvertRecommendationToActionItemCommand(int AiAnalysisId, int RecommendationIndex) : ICommand<ActionItemDto>;

public class ConvertRecommendationToActionItemCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext,
    IAiAnalysisResultJsonSerializer resultJsonSerializer)
    : ICommandHandler<ConvertRecommendationToActionItemCommand, ActionItemDto>
{
    public async Task<ActionItemDto> Handle(ConvertRecommendationToActionItemCommand request, CancellationToken cancellationToken)
    {
        var actionItemExists = await context.ActionItems
            .AsNoTracking()
            .AnyAsync(x =>
                x.UserId == userContext.UserId
                && x.AiAnalysisId == request.AiAnalysisId
                && x.RecommendationIndex == request.RecommendationIndex,
                cancellationToken);

        if (actionItemExists)
        {
            throw new ConflictException(
                $"Recommendation at index '{request.RecommendationIndex}' for AiAnalysis '{request.AiAnalysisId}' has already been converted to an action item.");
        }

        var aiAnalysis = await context.AiAnalyses
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.AiAnalysisId && x.UserId == userContext.UserId, cancellationToken);

        if (aiAnalysis is null)
        {
            throw new NotFoundException($"AiAnalysis with ID '{request.AiAnalysisId}' was not found for the current user.");
        }

        var analysisResult = resultJsonSerializer.DeserializeOrFallback(aiAnalysis.ResultJson);
        var recommendations = analysisResult.Recommendations ?? [];

        if (request.RecommendationIndex >= recommendations.Count)
        {
            throw new BadRequestException(
                $"Recommendation index '{request.RecommendationIndex}' is out of range for AiAnalysis '{request.AiAnalysisId}'.");
        }

        var recommendation = recommendations[request.RecommendationIndex];
        if (recommendation is null)
        {
            throw new BadRequestException(
                $"Recommendation at index '{request.RecommendationIndex}' is empty for AiAnalysis '{request.AiAnalysisId}'.");
        }

        var title = recommendation.Title?.Trim() ?? string.Empty;
        var body = recommendation.Body?.Trim() ?? string.Empty;

        string content;
        if (!string.IsNullOrWhiteSpace(title) && !string.IsNullOrWhiteSpace(body))
        {
            content = $"{title}\n{body}";
        }
        else if (!string.IsNullOrWhiteSpace(title))
        {
            content = title;
        }
        else if (!string.IsNullOrWhiteSpace(body))
        {
            content = body;
        }
        else
        {
            throw new BadRequestException("Recommendation content is empty and cannot be converted to an action item.");
        }

        var actionItem = new ActionItem
        {
            UserId = userContext.UserId,
            JournalItemId = aiAnalysis.JournalItemId,
            Content = content,
            IsCompleted = false,
            AiAnalysisId = request.AiAnalysisId,
            RecommendationIndex = request.RecommendationIndex
        };

        context.ActionItems.Add(actionItem);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            actionItemExists = await context.ActionItems
                .AsNoTracking()
                .AnyAsync(x =>
                    x.UserId == userContext.UserId
                    && x.AiAnalysisId == request.AiAnalysisId
                    && x.RecommendationIndex == request.RecommendationIndex,
                    cancellationToken);

            if (actionItemExists)
            {
                throw new ConflictException(
                    $"Recommendation at index '{request.RecommendationIndex}' for AiAnalysis '{request.AiAnalysisId}' has already been converted to an action item.");
            }

            throw;
        }

        return new ActionItemDto(
            actionItem.Id,
            actionItem.JournalItemId,
            actionItem.Content,
            actionItem.IsCompleted,
            actionItem.AiAnalysisId,
            actionItem.RecommendationIndex);
    }
}
