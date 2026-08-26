using AutoMapper;
using JAM.Application.DTOs;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Queries.AiAnalyses.GetAll;

public record GetAllAiAnalysesQuery() : IRequest<List<AiAnalysisDto>>;

public class GetAllAiAnalysesQueryHandler(IApplicationDbContext context, IUserContext userContext, IMapper mapper) : IRequestHandler<GetAllAiAnalysesQuery, List<AiAnalysisDto>>
{
    public async Task<List<AiAnalysisDto>> Handle(GetAllAiAnalysesQuery request, CancellationToken cancellationToken)
    {
        var aiAnalyses = await context.AiAnalyses.AsNoTracking().Where(x => x.UserId == userContext.UserId).OrderByDescending(x => x.CreatedOn).ToListAsync(cancellationToken);

        return mapper.Map<List<AiAnalysisDto>>(aiAnalyses);
    }
}
