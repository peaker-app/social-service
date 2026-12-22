using Common.Application.Abstractions;
using Common.Infrastructure.Messaging;
using Common.Infrastructure.Persistence;
using Common.Infrastructure.Persistence.Outbox;
using Common.Infrastructure.Time;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SocialService.Domain.DeletedUsers;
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
            bus.AddConsumer<UserDeletedConsumer>()));

        return services;
    }

    private static void AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
        services.AddSingleton<AuditableEntityInterceptor>();
        services.AddSingleton<ConcurrencyConflictInterceptor>();
        services.AddCommonOutbox<SocialDbContext>(configuration);

        services.AddSocialDbContext();
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<SocialDbContext>());
        services.AddScoped<IDeletedUserRepository, DeletedUserRepository>();
    }

    private static void AddSocialDbContext(this IServiceCollection services) =>
        services.AddDbContext<SocialDbContext>((provider, options) => options
            .UseNpgsql(ResolveConnectionString(provider))
            .AddInterceptors(
                provider.GetRequiredService<AuditableEntityInterceptor>(),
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
