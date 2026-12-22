using Common.Application.Abstractions;
using Common.Infrastructure.Messaging;
using Common.Infrastructure.Persistence;
using Common.Infrastructure.Persistence.Outbox;
using Common.Infrastructure.Time;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SocialService.Application.Abstractions;
using SocialService.Domain.Blocks;
using SocialService.Domain.DeletedUsers;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Follows;
using SocialService.Domain.Kudos;
using SocialService.Domain.Follows.Events;
using SocialService.Infrastructure.Messaging;
using SocialService.Domain.Profiles;
using SocialService.Infrastructure.Messaging.Consumers;
using SocialService.Infrastructure.Persistence;
using SocialService.Infrastructure.Persistence.Repositories;

namespace SocialService.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddPersistence(configuration);
        services.AddEventBus(configuration, new EventBusRegistration("social", bus =>
        {
            bus.AddConsumer<UserDeletedConsumer>();
            bus.AddConsumer<ProfileUpdatedConsumer>();
            bus.AddConsumer<AscentRegisteredConsumer>();
            bus.AddConsumer<AscentUpdatedConsumer>();
            bus.AddConsumer<AscentDeletedConsumer>();
            bus.AddConsumer<PeakRenamedConsumer>();
            bus.AddConsumer<PeakUpdatedConsumer>();
        }));
        services.AddScoped<IDomainEventHandler<FollowAcceptedDomainEvent>, FollowAcceptedDomainEventHandler>();

        return services;
    }

    private static void AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
        services.AddSingleton<AuditableEntityInterceptor>();
        services.AddSingleton<ConcurrencyConflictInterceptor>();
        services.AddSingleton<PairConcurrencyInterceptor>();
        services.AddCommonOutbox<SocialDbContext>(configuration);

        services.AddSocialDbContext();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<SocialDbContext>());
        services.AddScoped<IDeletedUserRepository, DeletedUserRepository>();
        services.AddScoped<ISocialProfileRepository, SocialProfileRepository>();
        services.AddScoped<IFollowRepository, FollowRepository>();
        services.AddScoped<IBlockRepository, BlockRepository>();
        services.AddScoped<IFollowReader, FollowReader>();
        services.AddScoped<IBlockReader, BlockReader>();
        services.AddScoped<IRelationshipReader, RelationshipReader>();
        services.AddScoped<IFeedAscentRepository, FeedAscentRepository>();
        services.AddScoped<IFeedReader, FeedReader>();
        services.AddScoped<IKudoRepository, KudoRepository>();
        services.AddScoped<IKudoReader, KudoReader>();
    }

    private static void AddSocialDbContext(this IServiceCollection services) =>
        services.AddDbContext<SocialDbContext>((provider, options) => options
            .UseNpgsql(ResolveConnectionString(provider))
            .AddInterceptors(
                provider.GetRequiredService<AuditableEntityInterceptor>(),
                provider.GetRequiredService<PairConcurrencyInterceptor>(),
                provider.GetRequiredService<OutboxInterceptor>(),
                provider.GetRequiredService<ConcurrencyConflictInterceptor>()));

    private static string ResolveConnectionString(IServiceProvider provider)
    {
        string? connectionString = provider.GetRequiredService<IConfiguration>()
            .GetConnectionString("SocialDatabase");

        return string.IsNullOrWhiteSpace(connectionString)
            ? throw new InvalidOperationException("Connection string 'SocialDatabase' is not configured.")
            : connectionString;
    }
}
