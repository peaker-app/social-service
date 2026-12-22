using Common.Application.Abstractions;
using Common.Infrastructure.Persistence.Idempotency;
using Common.Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;
using SocialService.Domain.DeletedUsers;

namespace SocialService.Infrastructure.Persistence;

public sealed class SocialDbContext(DbContextOptions<SocialDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<DeletedUser> DeletedUsers => Set<DeletedUser>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SocialDbContext).Assembly);
        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new ProcessedMessageConfiguration());
    }
}
