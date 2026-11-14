using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using JAM.Domain.JournalItems;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Journals.GetById;

public record GetJournalByIdQuery(int Id) : IQuery<JournalDto>;

public class GetJournalByIdQueryHandler(IApplicationDbContext context, IUserContext userContext) : IQueryHandler<GetJournalByIdQuery, JournalDto>
{
    public async Task<JournalDto> Handle(GetJournalByIdQuery request, CancellationToken cancellationToken)
    {
        var journal = await context.Journals
            .AsNoTracking()
            .Include(x => x.JournalItems)
            .Where(x => x.Id == request.Id && x.UserId == userContext.UserId)
            .Select(x => new JournalDto(
                x.Id,
                x.Name,
                x.Description,
                x.Color,
                x.IsFavorite,
                x.Status.ToString(),
                x.JournalItems
                .Select(ji => ji.Id)
                .ToList(),
                x.JournalItems
                .SelectMany(ji => ji.Tags)
                .Select(t => t.Id)
                .Distinct()
                .ToList(),
                CalculateStreak(x.JournalItems),
                x.CreatedOn,
                x.CreatedBy,
                x.ModifiedOn,
                x.ModifiedBy
            ))
            .SingleOrDefaultAsync(cancellationToken); ;

        if (journal is null)
        {
            throw new NotFoundException($"Journal with ID '{request.Id}' was not found for the current user.");
        }

        return journal;
    }

    // TODO: Move to a shared utility class if needed elsewhere
    private static int CalculateStreak(IEnumerable<JournalItem> items)
    {
        var journalItemDates = items
            .Select(ji => ji.CreatedOn.Date)
            .Distinct()
            .OrderByDescending(date => date)
            .ToList();

        var streak = 0;
        var currentDate = DateTimeOffset.UtcNow.Date;

        foreach (var date in journalItemDates)
        {
            if (date == currentDate)
            {
                streak++;
                currentDate = currentDate.AddDays(-1);
            }
            else
            {
                break;
            }
        }

        return streak;
    }
}
