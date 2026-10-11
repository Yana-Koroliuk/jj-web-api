using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Exceptions;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Tags.GetByJournalId;

public record GetTagsByJournalIdQuery(int JournalId) : IQuery<List<TagDto>>;

public class GetTagsByJournalIdQueryHandler(IApplicationDbContext context, IUserContext userContext) : IQueryHandler<GetTagsByJournalIdQuery, List<TagDto>>
{
    public async Task<List<TagDto>> Handle(GetTagsByJournalIdQuery request, CancellationToken cancellationToken)
    {
        var journal = await context.Journals.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.JournalId && x.UserId == userContext.UserId, cancellationToken);

        if (journal is null)
        {
            throw new NotFoundException($"Journal with ID '{request.JournalId}' was not found for the current user.");
        }

        var tagIds = await context.JournalItems
            .AsNoTracking()
            .Where(ji => ji.JournalId == request.JournalId && ji.UserId == userContext.UserId)
            .SelectMany(ji => ji.Tags)
            .Select(t => t.Id)
            .Distinct()
            .ToListAsync(cancellationToken);

        if (tagIds.Count == 0)
        {
            return [];
        }

        var tags = await context.Tags
            .AsNoTracking()
            .Where(t => tagIds.Contains(t.Id))
            .Select(t => new TagDto(
                t.Id,
                t.Name,
                t.Color,
                t.JournalItems
                .Where(ji => ji.JournalId == request.JournalId && ji.UserId == userContext.UserId)
                .Select(ji => ji.Id)
                .ToList(),
                t.CreatedOn,
                t.CreatedBy,
                t.ModifiedOn,
                t.ModifiedBy
            ))
            .ToListAsync(cancellationToken);

        return tags;
    }
}
