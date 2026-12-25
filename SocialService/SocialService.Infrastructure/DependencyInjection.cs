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
using SocialService.Domain.Challenges;
using SocialService.Domain.Clubs;
using SocialService.Domain.Comments;
using SocialService.Domain.DeletedUsers;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Follows;
using SocialService.Domain.Kudos;
using SocialService.Domain.Follows.Events;
using SocialService.Domain.Moderation;
using SocialService.Domain.Moderation.Events;
using SocialService.Domain.Notifications;
using SocialService.Infrastructure.Mail;
using SocialService.Infrastructure.Push;
using SocialService.Domain.PushDevices;
using SocialService.Infrastructure.Maintenance;
using Microsoft.Extensions.Hosting;
using SocialService.Infrastructure.Messaging;
using SocialService.Domain.Profiles;
using SocialService.Infrastructure.Messaging.Consumers;
using SocialService.Infrastructure.Persistence;
using SocialService.Infrastructure.Persistence.Repositories;
using Common.Application.Images;
using Common.Infrastructure.Observability;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SocialService.Domain.Clubs.Events;
using SocialService.Infrastructure.ExternalServices.ClubAvatars;
using SocialService.Domain.Suggestions;
using SocialService.Infrastructure.Suggestions;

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
        services.AddScoped<IDomainEventHandler<ContentModeratedDomainEvent>, ContentModeratedDomainEventHandler>();
        services.AddScoped<IDomainEventHandler<NoticeReceivedDomainEvent>, NoticeReceivedDomainEventHandler>();
        services.AddScoped<IDomainEventHandler<NoticeResolvedDomainEvent>, NoticeResolvedDomainEventHandler>();
        services.AddScoped<IDomainEventHandler<ClubAvatarStoredDomainEvent>, ClubAvatarStoredDomainEventHandler>();
        services.AddScoped<IDomainEventHandler<ClubAvatarReplacedDomainEvent>, ClubAvatarReplacedDomainEventHandler>();
        services.AddClubAvatars(configuration);
        services.AddModerationMail(configuration);
        services.AddDataRetention(configuration);
        services.AddPush(configuration);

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
        services.AddScoped<ICommentRepository, CommentRepository>();
        services.AddScoped<ICommentReader, CommentReader>();
        services.AddScoped<IClubRepository, ClubRepository>();
        services.AddScoped<IClubReader, ClubReader>();
        services.AddScoped<IReportRepository, ReportRepository>();
        services.AddScoped<IReportReader, ReportReader>();
        services.AddScoped<IModerationActionRepository, ModerationActionRepository>();
        services.AddScoped<IModerationActionReader, ModerationActionReader>();
        services.AddScoped<INotificationRepository, NotificationRepository>();
        services.AddScoped<INotificationReader, NotificationReader>();
        services.AddScoped<ISuggestionDismissalRepository, SuggestionDismissalRepository>();
        services.AddScoped<ISuggestionOptOutRepository, SuggestionOptOutRepository>();
        services.AddScoped<IChallengeRepository, ChallengeRepository>();
        services.AddScoped<IChallengeParticipationRepository, ChallengeParticipationRepository>();
        services.AddScoped<IChallengeBadgeRepository, ChallengeBadgeRepository>();
        services.AddScoped<IChallengeReader, ChallengeReader>();
        services.AddScoped<IChallengeAscentReader, ChallengeAscentReader>();
        services.AddScoped<IPushDeviceRepository, PushDeviceRepository>();
        services.AddScoped<IPushContentReader, PushContentReader>();
        services.AddMemoryCache();
        services.AddScoped<SuggestionScorer>();
        services.AddScoped<ISuggestionScorer, CachedSuggestionScorer>();
        services.AddScoped<ISuggestionReader, SuggestionReader>();
    }

    private static void AddPush(this IServiceCollection services, IConfiguration configuration)
    {
        IConfigurationSection section = configuration.GetSection(PushOptions.SectionName);
        services.Configure<PushOptions>(section);

        if (section.Get<PushOptions>()?.IsConfigured is true)
        {
            services.AddSingleton<IFcmAccessTokenSource, FcmAccessTokenSource>();
            services.AddHttpClient<IPushSender, FcmPushSender>();
        }
        else
        {
            services.AddSingleton<IPushSender, DisabledPushSender>();
        }
    }

    private static void AddModerationMail(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<ModerationMailOptions>()
            .Bind(configuration.GetSection(ModerationMailOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                options => options.HasValidReplyTo,
                $"'{ModerationMailOptions.SectionName}:{nameof(ModerationMailOptions.ReplyToAddress)}' no es una dirección de correo.")
            .ValidateOnStart();
        services.AddOptions<SmtpOptions>()
            .Bind(configuration.GetSection(SmtpOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate<IHostEnvironment>(
                (options, environment) => environment.IsDevelopment() || options.IsEncrypted,
                $"'{SmtpOptions.SectionName}:{nameof(SmtpOptions.Security)}' debe ser StartTls o SslOnConnect fuera " +
                "de Development: los correos de avisos (RF-MOD-02) llevan datos del notificante.")
            .Validate<IHostEnvironment>(
                (options, environment) => environment.IsDevelopment() || options.HasCredentials,
                $"'{SmtpOptions.SectionName}:{nameof(SmtpOptions.Username)}' y " +
                $"'{SmtpOptions.SectionName}:{nameof(SmtpOptions.Password)}' son obligatorios fuera de Development: " +
                "el relay SMTP rechaza los envíos sin autenticar.")
            .ValidateOnStart();

        services.AddScoped<SmtpMailer>();
        services.AddScoped<INoticeMailSender, SmtpNoticeMailSender>();
    }

    private static void AddClubAvatars(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<CloudinaryOptions>()
            .Bind(configuration.GetSection(CloudinaryOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(options => options.HasValidAuthTokenKey, "Cloudinary:AuthTokenKey debe estar vacía o ser hexadecimal.")
            .ValidateOnStart();
        services.Configure<ClubAvatarSweepOptions>(configuration.GetSection(ClubAvatarSweepOptions.SectionName));
        services.AddSingleton<CloudinaryFactory>();
        services.TryAddSingleton<CompensationMetrics>();
        services.TryAddSingleton<IImageValidator, ImageValidator>();
        services.AddSingleton<IClubAvatarUrlSigner, CloudinaryClubAvatarUrlSigner>();
        services.AddScoped<IClubAvatarStorage, CloudinaryClubAvatarStorage>();
        services.AddScoped<IClubAvatarInventory, CloudinaryClubAvatarInventory>();
        services.AddHostedService<OrphanedClubAvatarSweeper>();
    }

    private static void AddDataRetention(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<DataRetentionOptions>(configuration.GetSection(DataRetentionOptions.SectionName));
        services.AddHostedService<SocialRetentionSweeper>();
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
