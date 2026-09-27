using FluentValidation;
using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Domain.JournalItems;
using JAM.Domain.Tags;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.JournalItems.Create;

public record CreateJournalItemCommand(int JournalId, string ContentPlain, string ContentJson, int? Mood, List<int>? TagIds) : ICommand<int>;

public class CreateJournalItemCommandHandler(IApplicationDbContext context, IUserContext userContext) : ICommandHandler<CreateJournalItemCommand, int>
{
    public async Task<int> Handle(CreateJournalItemCommand request, CancellationToken cancellationToken)
    {
        var journal = await context.Journals.FirstOrDefaultAsync(x => x.Id == request.JournalId && x.UserId == userContext.UserId, cancellationToken);

        if (journal is null)
        {
            throw new NotFoundException($"Journal with ID '{request.JournalId}' was not found for the current user.");
        }

        var tags = await LoadAndValidateTags(request.TagIds, cancellationToken);

        var journalItem = new JournalItem
        {
            JournalId = request.JournalId,
            UserId = userContext.UserId,
            ContentPlain = request.ContentPlain,
            ContentJson = request.ContentJson,
            Mood = request.Mood,
            Tags = tags
        };

        context.JournalItems.Add(journalItem);
        await context.SaveChangesAsync(cancellationToken);

        return journalItem.Id;
    }

    // TODO: Move to a shared utility class if needed elsewhere
    private async Task<List<Tag>> LoadAndValidateTags(IEnumerable<int>? tagIds, CancellationToken cancellationToken)
    {
        var ids = tagIds?.Distinct().ToList() ?? [];

        if (ids.Count == 0) return [];

        var tags = await context.Tags
                .Where(t => ids.Contains(t.Id) && t.UserId == userContext.UserId)
                .ToListAsync(cancellationToken);

        if (tags.Count != ids.Count)
        {
            throw new ValidationException("One or more tag IDs are invalid.");
        }

        return tags;
    }
}
