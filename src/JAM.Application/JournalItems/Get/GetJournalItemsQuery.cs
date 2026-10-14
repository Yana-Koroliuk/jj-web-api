using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.JournalItems.Get;

public record GetJournalItemsQuery(
    int? JournalId = null,
    string? Query = null,
    IReadOnlyCollection<int>? TagIds = null,
    IReadOnlyCollection<int>? Moods = null) : IQuery<List<JournalItemDto>>;

public class GetJournalItemsQueryHandler(IApplicationDbContext context, IUserContext userContext) : IQueryHandler<GetJournalItemsQuery, List<JournalItemDto>>
{
    public async Task<List<JournalItemDto>> Handle(GetJournalItemsQuery request, CancellationToken cancellationToken)
    {
        var query = context.JournalItems
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId);

        if (request.JournalId.HasValue)
        {
            query = query.Where(x => x.JournalId == request.JournalId.Value);
        }

        var tagIds = request.TagIds?
            .Distinct()
            .ToArray();

        if (tagIds is { Length: > 0 })
        {
            query = query.Where(x => x.Tags.Any(t => tagIds.Contains(t.Id)));
        }

        var moods = request.Moods?
            .Distinct()
            .ToArray();

        if (moods is { Length: > 0 })
        {
            query = query.Where(x => x.Mood.HasValue && moods.Contains(x.Mood.Value));
        }

        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var pattern = $"%{request.Query.Trim()}%";

            query = query.Where(x =>
                EF.Functions.Like(x.ContentPlain, pattern) ||
                x.Tags.Any(t => EF.Functions.Like(t.Name, pattern)) ||
                EF.Functions.Like(x.Journal.Name, pattern));
        }

        var journalItems = await query
            .OrderByDescending(x => x.CreatedOn)
            .Select(x => new JournalItemDto(
                x.Id,
                x.JournalId,
                x.ContentPlain,
                x.ContentJson,
                x.Mood,
                x.Tags
                .Select(t => new TagDto(
                    t.Id,
                    t.Name,
                    t.Color,
                    t.JournalItems
                    .Select(ji => ji.Id)
                    .ToList(),
                    t.CreatedOn,
                    t.CreatedBy,
                    t.ModifiedOn,
                    t.ModifiedBy
                    ))
                .ToList(),
                x.CreatedOn,
                x.CreatedBy,
                x.ModifiedOn,
                x.ModifiedBy
            ))
            .ToListAsync(cancellationToken);

        return journalItems;
    }
}
