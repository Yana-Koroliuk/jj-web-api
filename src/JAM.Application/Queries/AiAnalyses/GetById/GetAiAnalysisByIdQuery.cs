using AutoMapper;
using JAM.Application.DTOs;
using JAM.Application.Exceptions;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Queries.AiAnalyses.GetById;

public record GetAiAnalysisByIdQuery(int Id) : IRequest<AiAnalysisDto>;

public class GetAiAnalysisByIdQueryHandler(IApplicationDbContext context, IUserContext userContext, IMapper mapper) : IRequestHandler<GetAiAnalysisByIdQuery, AiAnalysisDto>
{
    public async Task<AiAnalysisDto> Handle(GetAiAnalysisByIdQuery request, CancellationToken cancellationToken)
    {
        var aiAnalysis = await context.AiAnalyses.AsNoTracking().FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == userContext.UserId, cancellationToken);

        if (aiAnalysis is null)
        {
            throw new NotFoundException($"AiAnalysis with ID '{request.Id}' was not found for the current user.");
        }

        return mapper.Map<AiAnalysisDto>(aiAnalysis);
    }
}
