using AutoMapper;
using JAM.Application.DTOs;
using JAM.Application.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Queries.AiAnalyses.GetAllByJournalItemId;

public record GetAllAiAnalysesByJournalItemIdQuery(int JournalItemId) : IRequest<List<AiAnalysisDto>>;

public class GetAllAiAnalysesByJournalItemQueryHandler(IApplicationDbContext context, IUserContext userContext, IMapper mapper) : IRequestHandler<GetAllAiAnalysesByJournalItemIdQuery, List<AiAnalysisDto>>
{
    public async Task<List<AiAnalysisDto>> Handle(GetAllAiAnalysesByJournalItemIdQuery request, CancellationToken cancellationToken)
    {
        var aiAnalyses = await context.AiAnalyses.AsNoTracking().Where(x => x.JournalItemId == request.JournalItemId && x.UserId == userContext.UserId).OrderByDescending(x => x.CreatedOn).ToListAsync(cancellationToken);

        return mapper.Map<List<AiAnalysisDto>>(aiAnalyses);
    }
}
