using JAM.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Abstractions.Data;

public interface IApplicationDbContext
{
    DbSet<AiAnalysis> AiAnalyses { get; }
    DbSet<AiPersona> AiPersonas { get; }
    DbSet<Journal> Journals { get; }
    DbSet<JournalItem> JournalItems { get; }
    DbSet<StripeMapping> StripeMappings { get; }
    DbSet<Feature> Features { get; }
    DbSet<Tag> Tags { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
