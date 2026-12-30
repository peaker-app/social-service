using SocialService.Application.Kudos.Access;
using Common.Application.Behaviors;
using SocialService.Application.Blocks;
using SocialService.Application.Challenges;
using SocialService.Application.Clubs;
using SocialService.Application.FeedAscents;
using SocialService.Application.Follows;
using SocialService.Application.Moderation.Access;
using SocialService.Application.Moderation.ModerateContent;
using SocialService.Application.Notifications;
using SocialService.Application.Notifications.Push;
using SocialService.Domain.Notifications.Events;
using Common.Application.Abstractions;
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
        services.AddScoped<ClubNameGuard>();
        services.AddScoped<ClubChangeRunner>();
        services.AddScoped<ClubBlockGuard>();
        services.AddScoped<ReportTargetAccess>();
        services.AddScoped<ModerationTargetResolver>();
        services.AddScoped<ContentModerator>();
        services.AddScoped<Notifier>();
        services.AddScoped<CompanionTagNotices>();
        services.AddScoped<ChallengeProgressCalculator>();
        services.AddScoped<ChallengeAwards>();
        services.AddScoped<MyChallenges>();
        services.AddScoped<IDomainEventHandler<NotificationCreatedDomainEvent>, SendPushOnNotificationCreated>();

        return services;
    }
}
