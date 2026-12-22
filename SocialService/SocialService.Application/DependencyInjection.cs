using SocialService.Application.Kudos.Access;
using Common.Application.Behaviors;
using SocialService.Application.Blocks;
using SocialService.Application.Follows;
using SocialService.Application.Users;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace SocialService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly);
            configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
            configuration.AddOpenBehavior(typeof(LoggingBehavior<,>));
        });

        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, includeInternalTypes: true);
        services.AddScoped<ActiveAccountGuard>();
        services.AddScoped<FollowListAccess>();
        services.AddScoped<BlockGuard>();
        services.AddScoped<FeedAscentAccess>();

        return services;
    }
}
