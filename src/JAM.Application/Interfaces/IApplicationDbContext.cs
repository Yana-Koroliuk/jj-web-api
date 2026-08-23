using JAM.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Interfaces;

public interface IApplicationDbContext
{
    DbSet<AiPersona> AiPersonas { get; }
    DbSet<Journal> Journals { get; }
    DbSet<JournalItem> JournalItems { get; }
    DbSet<Tag> Tags { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
