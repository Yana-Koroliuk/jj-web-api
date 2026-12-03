using JAM.Application.Abstractions.Data;
using JAM.Domain.Abstractions;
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
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Reflection;
using System.Security.Claims;

namespace JAM.Infrastructure.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options, ILogger<ApplicationDbContext> logger, IHttpContextAccessor httpContextAccessor)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<AiAnalysis> AiAnalyses => Set<AiAnalysis>();
    public DbSet<AiAnalysisQuotaUsage> AiAnalysisQuotaUsages => Set<AiAnalysisQuotaUsage>();
    public DbSet<ActionItem> ActionItems => Set<ActionItem>();
    public DbSet<AiPersona> AiPersonas => Set<AiPersona>();
    public DbSet<UserFeedback> UserFeedbacks => Set<UserFeedback>();
    public DbSet<Journal> Journals => Set<Journal>();
    public DbSet<JournalItem> JournalItems => Set<JournalItem>();
    public DbSet<RagDocumentIndexState> RagDocumentIndexStates => Set<RagDocumentIndexState>();
    public DbSet<StripeMapping> StripeMappings => Set<StripeMapping>();
    public DbSet<StripeFeature> Features => Set<StripeFeature>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<UserPattern> UserPatterns => Set<UserPattern>();
    public DbSet<UserPatternEvidence> UserPatternEvidence => Set<UserPatternEvidence>();
    public DbSet<UserPatternQuotaUsage> UserPatternQuotaUsages => Set<UserPatternQuotaUsage>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }

    public override int SaveChanges()
    {
        HandleAuditableEntity();

        return base.SaveChanges();
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        HandleAuditableEntity();

        return await base.SaveChangesAsync(cancellationToken);
    }

    private void HandleAuditableEntity()
    {
        var userId = httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";

        foreach (var entry in ChangeTracker.Entries<AuditableEntity>())
        {
            if (entry.State is EntityState.Added)
            {
                entry.Entity.CreatedOn = DateTimeOffset.UtcNow;
                if (string.IsNullOrWhiteSpace(entry.Entity.CreatedBy))
                {
                    entry.Entity.CreatedBy = userId;
                }

                logger.LogInformation(
                    "Auditable entity added by {UserId} at {Time}. EntityType: {EntityType}.",
                    entry.Entity.CreatedBy,
                    entry.Entity.CreatedOn,
                    entry.Metadata.ClrType.Name);
            }
            else if (entry.State is EntityState.Modified)
            {
                entry.Entity.ModifiedOn = DateTimeOffset.UtcNow;
                entry.Entity.ModifiedBy = userId;

                logger.LogInformation(
                    "Auditable entity modified by {UserId} at {Time}. EntityType: {EntityType}.",
                    userId,
                    entry.Entity.ModifiedOn,
                    entry.Metadata.ClrType.Name);
            }
        }
    }
}
