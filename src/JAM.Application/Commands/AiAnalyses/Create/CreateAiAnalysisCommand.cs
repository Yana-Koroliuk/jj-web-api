using AutoMapper;
using JAM.Application.Exceptions;
using JAM.Application.Interfaces;
using JAM.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Commands.AiAnalyses.Create;

public record CreateAiAnalysisCommand(int JournalItemId, int AiPersonaId) : IRequest<int>;

public class CreateAiAnalysisCommandHandler(IApplicationDbContext context, IUserContext userContext, IMapper mapper) : IRequestHandler<CreateAiAnalysisCommand, int>
{
    public async Task<int> Handle(CreateAiAnalysisCommand request, CancellationToken cancellationToken)
    {
        var journalItem = await context.JournalItems.FirstOrDefaultAsync(x => x.Id == request.JournalItemId, cancellationToken);

        if (journalItem is null)
        {
            throw new NotFoundException($"JournalItem with ID '{request.JournalItemId}' was not found.");
        }

        var aiPersona = await context.AiPersonas.FirstOrDefaultAsync(x => x.Id == request.AiPersonaId, cancellationToken);

        if (aiPersona is null)
        {
            throw new NotFoundException($"AiPersona with ID '{request.AiPersonaId}' was not found.");
        }

        var prompt = $"\r\nAnalyze the following journal entry from the perspective of '{aiPersona.Name}'.\r\n{(string.IsNullOrEmpty(aiPersona.Description) ? "" : $"Description: {aiPersona.Description}\n")}\r\n{(string.IsNullOrEmpty(aiPersona.Characteristics) ? "" : $"Characteristics: {aiPersona.Characteristics}\n")}\r\nJournal Entry:\r\n---\r\n{journalItem.Content}\r\n---\r\nProvide a detailed analysis including key insights, potential improvements, and actionable advice as if '{aiPersona.Name}' were personally reviewing this entry.\r\n";
        var insights = $"[AI Analysis Placeholder] Generated based on the following prompt:\n\n{prompt}";

        var aiAnalysis = mapper.Map<AiAnalysis>(request);

        aiAnalysis.Insights = insights;
        aiAnalysis.UserId = userContext.UserId;

        context.AiAnalyses.Add(aiAnalysis);
        await context.SaveChangesAsync(cancellationToken);

        return aiAnalysis.Id;
    }
}
