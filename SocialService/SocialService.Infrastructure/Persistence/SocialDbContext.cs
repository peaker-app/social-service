using Common.Application.Abstractions;
using Common.Infrastructure.Persistence.Idempotency;
using Common.Infrastructure.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;
using SocialService.Domain.Blocks;
using SocialService.Domain.Challenges;
using SocialService.Domain.Clubs;
using SocialService.Domain.Comments;
using SocialService.Domain.DeletedUsers;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Follows;
using SocialService.Domain.Kudos;
using SocialService.Domain.Moderation;
using SocialService.Domain.Notifications;
using SocialService.Domain.Profiles;
using SocialService.Domain.PushDevices;
using SocialService.Domain.Suggestions;

namespace SocialService.Infrastructure.Persistence;

public sealed class SocialDbContext(DbContextOptions<SocialDbContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<DeletedUser> DeletedUsers => Set<DeletedUser>();

    public DbSet<SocialProfile> Profiles => Set<SocialProfile>();

    public DbSet<Follow> Follows => Set<Follow>();

    public DbSet<Block> Blocks => Set<Block>();

    public DbSet<FeedAscent> FeedAscents => Set<FeedAscent>();

    public DbSet<Kudo> Kudos => Set<Kudo>();

    public DbSet<Comment> Comments => Set<Comment>();

    public DbSet<Club> Clubs => Set<Club>();

    public DbSet<Report> Reports => Set<Report>();

    public DbSet<ModerationAction> ModerationActions => Set<ModerationAction>();

    public DbSet<Notification> Notifications => Set<Notification>();

    public DbSet<SuggestionDismissal> SuggestionDismissals => Set<SuggestionDismissal>();

    public DbSet<SuggestionOptOut> SuggestionOptOuts => Set<SuggestionOptOut>();

    public DbSet<Challenge> Challenges => Set<Challenge>();

    public DbSet<ChallengeParticipation> ChallengeParticipations => Set<ChallengeParticipation>();

    public DbSet<ChallengeBadge> ChallengeBadges => Set<ChallengeBadge>();

    public DbSet<PushDevice> PushDevices => Set<PushDevice>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresExtension("unaccent");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SocialDbContext).Assembly);
        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new ProcessedMessageConfiguration());
    }
}
