using AutoMapper;
using JAM.Application.DTOs;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Queries.Tag.GetAll;

public record GetAllTagsQuery() : IRequest<List<TagDto>>;

public class GetAllTagsHandler(IApplicationDbContext context, IUserContext userContext, IMapper mapper) : IRequestHandler<GetAllTagsQuery, List<TagDto>>
{
    public async Task<List<TagDto>> Handle(GetAllTagsQuery request, CancellationToken cancellationToken)
    {
        var tags = await context.Tags.AsNoTracking().Where(x => x.UserId == userContext.UserId).ToListAsync(cancellationToken);

        return mapper.Map<List<TagDto>>(tags);
    }
}
