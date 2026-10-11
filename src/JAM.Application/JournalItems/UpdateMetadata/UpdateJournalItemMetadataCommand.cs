using FluentValidation;
using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Domain.Tags;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.JournalItems.UpdateMetadata;

public record UpdateJournalItemMetadataCommand(int Id, int? Mood, List<int>? TagIds) : ICommand<int>;

public class UpdateJournalItemMetadataCommandHandler(IApplicationDbContext context, IUserContext userContext)
    : ICommandHandler<UpdateJournalItemMetadataCommand, int>
{
    public async Task<int> Handle(UpdateJournalItemMetadataCommand request, CancellationToken cancellationToken)
    {
        var journalItem = await context.JournalItems
            .Include(x => x.Tags)
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (journalItem is null)
        {
            throw new NotFoundException($"Journal with ID '{request.Id}' was not found for the current user.");
        }

        var tags = await LoadAndValidateTags(request.TagIds, cancellationToken);

        journalItem.Mood = request.Mood;
        journalItem.Tags = tags;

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
