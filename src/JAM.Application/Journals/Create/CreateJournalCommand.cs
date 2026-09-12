using JAM.Application.Abstractions.Data;
using JAM.Application.Abstractions.Messaging;
using JAM.Application.Abstractions.Security;
using JAM.Domain.Entities;

namespace JAM.Application.Journals.Create;

public record CreateJournalCommand(string Name, string? Description, string Color, bool IsFavorite = false) : ICommand<int>;

public class CreateJournalCommandHandler(IApplicationDbContext context, IUserContext userContext) : ICommandHandler<CreateJournalCommand, int>
{
    public async Task<int> Handle(CreateJournalCommand request, CancellationToken cancellationToken)
    {
        var journal = new Journal
        {
            UserId = userContext.UserId,
            Name = request.Name,
            Description = request.Description,
            Color = request.Color,
            IsFavorite = request.IsFavorite
        };

        context.Journals.Add(journal);
        await context.SaveChangesAsync(cancellationToken);

        return journal.Id;
    }
}
