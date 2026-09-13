using FluentValidation;
using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.JournalItems.Update;

public record UpdateJournalItemCommand(int Id, string ContentPlain, string ContentJson, int? Mood, List<int>? TagIds) : ICommand<int>;

public class UpdateJournalItemCommandHandler(IApplicationDbContext context, IUserContext userContext) : ICommandHandler<UpdateJournalItemCommand, int>
{
    public async Task<int> Handle(UpdateJournalItemCommand request, CancellationToken cancellationToken)
    {
        var journalItem = await context.JournalItems
            .Include(x => x.Tags)
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (journalItem is null)
        {
            throw new NotFoundException($"Journal with ID '{request.Id}' was not found for the current user.");
        }

        var tags = await LoadAndValidateTags(request.TagIds, cancellationToken);

        journalItem.ContentPlain = request.ContentPlain;
        journalItem.ContentJson = request.ContentJson;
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
