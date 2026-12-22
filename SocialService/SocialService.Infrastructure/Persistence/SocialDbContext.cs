using Common.Application.Abstractions;
using Common.Infrastructure.Persistence.Idempotency;
using Common.Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;
using SocialService.Domain.Blocks;
using SocialService.Domain.DeletedUsers;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Follows;
using SocialService.Domain.Kudos;
using SocialService.Domain.Profiles;

namespace SocialService.Infrastructure.Persistence;

public sealed class SocialDbContext(DbContextOptions<SocialDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<DeletedUser> DeletedUsers => Set<DeletedUser>();

    public DbSet<SocialProfile> Profiles => Set<SocialProfile>();

    public DbSet<Follow> Follows => Set<Follow>();

    public DbSet<Block> Blocks => Set<Block>();

    public DbSet<FeedAscent> FeedAscents => Set<FeedAscent>();

    public DbSet<Kudo> Kudos => Set<Kudo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SocialDbContext).Assembly);
        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new ProcessedMessageConfiguration());
    }
}
