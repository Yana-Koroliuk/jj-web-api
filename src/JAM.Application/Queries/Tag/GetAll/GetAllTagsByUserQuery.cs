using AutoMapper;
using JAM.Application.DTOs;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Queries.Tag.GetAll;

public record GettAllTagsByUserQuery() : IRequest<List<TagDto>>;

public class GettAllTagsByUserHandler(IApplicationDbContext context, IUserContext userContext, IMapper mapper) : IRequestHandler<GettAllTagsByUserQuery, List<TagDto>>
{
    public async Task<List<TagDto>> Handle(GettAllTagsByUserQuery request, CancellationToken cancellationToken)
    {
        var tags = await context.Tags.AsNoTracking().Where(x => x.UserId == userContext.UserId).ToListAsync(cancellationToken);

        return mapper.Map<List<TagDto>>(tags);
    }
}
