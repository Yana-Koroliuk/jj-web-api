using FluentValidation;
using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.UserPatterns.Create.Patterns;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.UserPatterns.Create;

public record CreateUserPatternsCommand(int JournalItemId) : ICommand<int>;

internal sealed class CreateUserPatternsCommandHandler(
    IApplicationDbContext context,
    IUserContext userContext,
    UserPatternContextProvider patternContextProvider,
    UserPatternPromptBuilder promptBuilder,
    UserPatternGenerator patternGenerator,
    UserPatternWriter patternWriter) : ICommandHandler<CreateUserPatternsCommand, int>
{
    public async Task<int> Handle(CreateUserPatternsCommand request, CancellationToken cancellationToken)
    {
        var journalItem = await context.JournalItems
            .FirstOrDefaultAsync(x => x.Id == request.JournalItemId && x.UserId == userContext.UserId, cancellationToken);

        if (journalItem is null)
        {
            throw new NotFoundException($"JournalItem with ID '{request.JournalItemId}' is not found.");
        }

        if (string.IsNullOrWhiteSpace(journalItem.ContentPlain))
        {
            throw new ValidationException($"JournalItem with ID '{request.JournalItemId}' has an empty content.");
        }

        var recentJournalItems = await patternContextProvider.GetRecentJournalItemsAsync(journalItem, cancellationToken);
        
        var systemPrompt = promptBuilder.BuildSystemPrompt();
        
        var userPrompt = promptBuilder.BuildUserPrompt(journalItem, recentJournalItems);

        var acceptedCandidates = await patternGenerator.GenerateAsync(systemPrompt, userPrompt, journalItem, recentJournalItems, cancellationToken);

        return await patternWriter.CreateAsync(userContext.UserId, acceptedCandidates, cancellationToken);
    }
}
