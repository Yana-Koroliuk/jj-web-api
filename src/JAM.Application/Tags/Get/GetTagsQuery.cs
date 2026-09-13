using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Tags.Get;

public record GetTagsQuery() : IQuery<List<TagDto>>;

public class GetTagsHandler(IApplicationDbContext context, IUserContext userContext) : IQueryHandler<GetTagsQuery, List<TagDto>>
{
    public async Task<List<TagDto>> Handle(GetTagsQuery request, CancellationToken cancellationToken)
    {
        var tags = await context.Tags
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId)
            .Select(x => new TagDto(
                x.Id,
                x.Name,
                x.Color,
                x.JournalItems
                .Select(ji => ji.Id)
                .ToList(),
                x.CreatedOn,
                x.CreatedBy,
                x.ModifiedOn,
                x.ModifiedBy
            ))
            .ToListAsync(cancellationToken);

        return tags;
    }
}
