using JAM.Application.Abstractions.Common;
using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.DTOs;
using JAM.Domain.Abstractions;
using JAM.Domain.AiPersonas;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.AiPersonas.GetPublic;

public record GetPublicAiPersonasQuery(
    int Page = 1,
    int PageSize = 8,
    string? Query = null,
    string? Type = null,
    string? Sort = null,
    string? Order = null
) : IQuery<PagedResult<AiPersonaDto>>;

public class GetPublicAiPersonasQueryHandler(IApplicationDbContext context) : IQueryHandler<GetPublicAiPersonasQuery, PagedResult<AiPersonaDto>>
{
    public async Task<PagedResult<AiPersonaDto>> Handle(GetPublicAiPersonasQuery request, CancellationToken cancellationToken)
    {
        var page = request.Page <= 0 ? 1 : request.Page;
        var size = request.PageSize <= 0 ? 8 : Math.Min(request.PageSize, 100);

        var sort = Enum.TryParse<AiPersonaSortBy>(request.Sort, true, out var sortEnum) ? sortEnum : AiPersonaSortBy.Popularity;
        var order = Enum.TryParse<AiPersonaSortOrder>(request.Order, true, out var orderEnum) ? orderEnum : AiPersonaSortOrder.Desc;
        var desc = order == AiPersonaSortOrder.Desc;

        var q = context.AiPersonas
            .AsNoTracking()
            .Where(p => p.Visibility == AiPersonaVisibility.Public && p.Status == EntityStatus.Active);

        if (!string.IsNullOrWhiteSpace(request.Query))
        {
            var sQuery = request.Query.Trim();
            var pattern = $"%{sQuery}%";

            q = q.Where(p =>
                EF.Functions.Like(p.Name, pattern) ||
                EF.Functions.Like(p.Description, pattern) ||
                (p.Characteristics != null && EF.Functions.Like(p.Characteristics, pattern)));
        }

        if (!string.IsNullOrWhiteSpace(request.Type) &&
            Enum.TryParse<AiPersonaType>(request.Type, true, out var typeEnum))
        {
            q = q.Where(p => p.Type == typeEnum);
        }

        var total = await q.CountAsync(cancellationToken);

        q = sort switch
        {
            AiPersonaSortBy.Name => desc
                ? q.OrderByDescending(p => p.Name)
                    .ThenByDescending(p => p.ModifiedOn ?? p.CreatedOn)
                    .ThenByDescending(p => p.Id)
                : q.OrderBy(p => p.Name)
                    .ThenBy(p => p.ModifiedOn ?? p.CreatedOn)
                    .ThenBy(p => p.Id),

            _ => desc
                ? q.OrderByDescending(p => p.AdoptionCount)
                    .ThenByDescending(p => p.ModifiedOn ?? p.CreatedOn)
                    .ThenByDescending(p => p.Id)
                : q.OrderBy(p => p.AdoptionCount)
                    .ThenBy(p => p.ModifiedOn ?? p.CreatedOn)
                    .ThenBy(p => p.Id),
        };

        var items = await q
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new AiPersonaDto(
                x.Id,
                x.Name,
                x.Description,
                x.Characteristics,
                x.VoiceProfile,
                x.AvatarSource,
                x.AdoptionCount,
                x.Type.ToString(),
                x.Visibility.ToString(),
                x.Status.ToString(),
                x.AiAnalyses
                .Select(aa => aa.Id)
                .ToList(),
                x.CreatedOn,
                x.CreatedBy,
                x.ModifiedOn,
                x.ModifiedBy
            ))
            .ToListAsync(cancellationToken);

        return new PagedResult<AiPersonaDto>(items, page, size, total);
    }
}
