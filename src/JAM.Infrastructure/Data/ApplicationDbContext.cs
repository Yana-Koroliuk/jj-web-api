using JAM.Application.Interfaces;
using JAM.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

namespace JAM.Infrastructure.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : DbContext(options), IApplicationDbContext
{
    public DbSet<Journal> Journals => Set<Journal>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }
}
