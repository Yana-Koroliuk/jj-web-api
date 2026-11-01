using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Application.DTOs;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.UserPatterns.Get;

public record GetUserPatternsQuery() : IQuery<List<UserPatternDto>>;

public sealed class GetUserPatternsQueryHandler(IApplicationDbContext context, IUserContext userContext) : IQueryHandler<GetUserPatternsQuery, List<UserPatternDto>>
{
    public async Task<List<UserPatternDto>> Handle(GetUserPatternsQuery request, CancellationToken cancellationToken)
    {
        return await context.UserPatterns
            .AsNoTracking()
            .Where(x => x.UserId == userContext.UserId)
            .OrderByDescending(x => x.LastSeenOn)
            .ThenByDescending(x => x.Id)
            .Select(x => new UserPatternDto(
                x.Id,
                x.Title,
                x.Summary,
                x.Category,
                x.Status,
                x.ConfidenceScore,
                x.EvidenceCount,
                x.LastSeenOn))
            .ToListAsync(cancellationToken);
    }
}
