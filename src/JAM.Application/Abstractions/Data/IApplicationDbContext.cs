using JAM.Domain.ActionItems;
using JAM.Domain.AiAnalyses;
using JAM.Domain.AiPersonas;
using JAM.Domain.Feedback;
using JAM.Domain.JournalItems;
using JAM.Domain.Journals;
using JAM.Domain.Rag;
using JAM.Domain.Stripe;
using JAM.Domain.Tags;
using JAM.Domain.UserPatterns;
using Microsoft.EntityFrameworkCore;

namespace JAM.Application.Abstractions.Data;

public interface IApplicationDbContext
{
    DbSet<AiAnalysis> AiAnalyses { get; }
    DbSet<AiAnalysisQuotaUsage> AiAnalysisQuotaUsages { get; }
    DbSet<ActionItem> ActionItems { get; }
    DbSet<AiPersona> AiPersonas { get; }
    DbSet<UserFeedback> UserFeedbacks { get; }
    DbSet<Journal> Journals { get; }
    DbSet<JournalItem> JournalItems { get; }
    DbSet<RagDocumentIndexState> RagDocumentIndexStates { get; }
    DbSet<StripeMapping> StripeMappings { get; }
    DbSet<StripeFeature> Features { get; }
    DbSet<Tag> Tags { get; }
    DbSet<UserPattern> UserPatterns { get; }
    DbSet<UserPatternEvidence> UserPatternEvidence { get; }
    DbSet<UserPatternQuotaUsage> UserPatternQuotaUsages { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
