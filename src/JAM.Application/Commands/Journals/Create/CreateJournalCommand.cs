using AutoMapper;
using JAM.Application.Interfaces;
using JAM.Domain.Entities;
using MediatR;

namespace JAM.Application.Commands.Journals.Create;

public record CreateJournalCommand(string Name) : IRequest<int>;

public class CreateJournalCommandHandler(IApplicationDbContext context, IUserContext userContext, IMapper mapper) : IRequestHandler<CreateJournalCommand, int>
{
    public async Task<int> Handle(CreateJournalCommand request, CancellationToken cancellationToken)
    {
        var journal = mapper.Map<Journal>(request);

        journal.UserId = userContext.UserId;

        context.Journals.Add(journal);
        await context.SaveChangesAsync(cancellationToken);

        return journal.Id;
    }
}
