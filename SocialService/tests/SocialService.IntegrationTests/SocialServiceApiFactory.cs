using System.Globalization;
using System.Net.Http.Headers;
using Common.Application.Abstractions;
using Common.Contracts.Users;
using MediatR;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SocialService.Domain.Moderation;
using SocialService.Infrastructure.Mail;
using Common.Infrastructure.Persistence.Outbox;
using MassTransit;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using SocialService.Domain.Challenges;
using SocialService.Domain.FeedAscents;
using SocialService.Domain.Follows;
using SocialService.Domain.Profiles;
using SocialService.Infrastructure.Persistence;
using SocialService.Infrastructure.Suggestions;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;
using Xunit;
using SocialService.Application.Abstractions;

namespace SocialService.IntegrationTests;

public sealed class SocialServiceApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const int PollAttempts = 20;

    private const string ExplainFeedSql = """
        EXPLAIN (ANALYZE, BUFFERS)
        SELECT u.* FROM (
          SELECT a.* FROM feed_ascents a
          WHERE NOT a.is_deleted AND a.moderation_status = 'Visible' AND a.visibility <> 'Private'
            AND a.registered_at_utc IS NOT NULL AND a.peak_name IS NOT NULL
            AND EXISTS (SELECT 1 FROM follows f WHERE f.follower_id = @viewer AND f.followee_id = a.user_id AND f.status = 'Accepted')
          UNION ALL
          SELECT DISTINCT t.* FROM feed_ascent_companions c
          JOIN LATERAL (
            SELECT a.* FROM feed_ascents a
            WHERE a.ascent_id = c.ascent_id AND NOT a.is_deleted AND a.moderation_status = 'Visible'
              AND a.visibility <> 'Private' AND a.registered_at_utc IS NOT NULL AND a.peak_name IS NOT NULL
            ORDER BY a.ascent_id LIMIT 1) t ON TRUE
          WHERE (c.user_id = @viewer OR c.user_id IN (SELECT f.followee_id FROM follows f WHERE f.follower_id = @viewer AND f.status = 'Accepted'))
            AND t.user_id <> @viewer
            AND t.user_id NOT IN (SELECT f.followee_id FROM follows f WHERE f.follower_id = @viewer AND f.status = 'Accepted')
            AND (c.user_id = @viewer OR (t.visibility = 'Public'
              AND EXISTS (SELECT 1 FROM profile_directory p WHERE p.user_id = t.user_id AND p.visibility = 'Public')))
            AND NOT EXISTS (SELECT 1 FROM blocks b WHERE b.blocker_id = t.user_id AND b.blocked_id = c.user_id)
            AND NOT EXISTS (SELECT 1 FROM blocks b WHERE b.blocker_id = c.user_id AND b.blocked_id = t.user_id)
          UNION ALL
          SELECT a.* FROM feed_ascents a
          WHERE a.user_id = @viewer AND NOT a.is_deleted AND a.moderation_status = 'Visible'
            AND a.registered_at_utc IS NOT NULL AND a.peak_name IS NOT NULL
        ) u
        ORDER BY u.registered_at_utc DESC, u.ascent_id DESC
        LIMIT @limit
        """;

    private const string ExplainSuggestionsSql = "EXPLAIN (ANALYZE, BUFFERS) " + SuggestionSql.Score;

    private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(500);

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("peaker_social")
        .WithUsername("peaker")
        .WithPassword("peaker")
        .Build();

    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:3-management-alpine").Build();

    private readonly TestTokenSigning _tokenSigning = new();

    public FakeNoticeMailSender MailSender { get; } = new();

    public FakeClubAvatarStorage ClubAvatarStorage { get; } = new();

    public FakePushSender PushSender { get; } = new();

    public HttpClient CreateAdminClient(Guid adminId)
    {
        HttpClient client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", _tokenSigning.CreateAccessToken(adminId, [PeakerRoles.Admin]));

        return client;
    }

    public async Task<TResponse> SendAsync<TResponse>(IRequest<TResponse> request)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();

        return await scope.ServiceProvider.GetRequiredService<ISender>().Send(request);
    }

    public async Task<Report?> ReadReportAsync(Guid reportId)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();

        return await context.Reports.AsNoTracking().FirstOrDefaultAsync(report => report.Id == reportId);
    }

    public async Task<SocialProfile?> ReadProfileAsync(Guid userId)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();

        return await context.Profiles.AsNoTracking().FirstOrDefaultAsync(profile => profile.Id == userId);
    }

    public async Task<int> CountNotificationsAsync(Guid recipientId)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();

        return await context.Notifications.AsNoTracking().CountAsync(notification => notification.RecipientId == recipientId);
    }

    public async Task<bool> WaitForPublishedModerationAsync(Guid actionId)
    {
        string action = actionId.ToString();

        for (int attempt = 0; attempt < PollAttempts; attempt++)
        {
            await using AsyncServiceScope scope = Services.CreateAsyncScope();
            SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();

            if (await context.Set<OutboxMessage>().AsNoTracking().AnyAsync(message =>
                    message.Type.Contains("ContentModeratedDomainEvent")
                    && message.Content.Contains(action)
                    && message.ProcessedAtUtc != null
                    && message.Error == null))
            {
                return true;
            }

            await Task.Delay(PollInterval);
        }

        return false;
    }

    public HttpClient CreateClientWithAudience(Guid userId, string audience)
    {
        HttpClient client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", _tokenSigning.CreateAccessTokenForAudience(userId, audience));

        return client;
    }

    public HttpClient CreateAuthenticatedClient(Guid userId) => CreateClientWithAudience(userId, TestTokenSigning.Audience);

    public async Task SeedProfileAsync(Guid userId, ProfileVisibility visibility)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();

        context.Profiles.Add(SocialProfile.Project(userId, visibility, DateTime.UtcNow.AddMinutes(-1)));
        await context.SaveChangesAsync();
    }

    public async Task PublishAsync<TMessage>(TMessage message)
        where TMessage : class
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        IPublishEndpoint publishEndpoint = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

        await publishEndpoint.Publish(message);
    }

    public async Task<ProfileVisibility?> ReadProfileVisibilityAsync(Guid userId)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();

        return await context.Profiles.AsNoTracking()
            .Where(profile => profile.Id == userId)
            .Select(profile => (ProfileVisibility?)profile.Visibility)
            .FirstOrDefaultAsync();
    }

    public async Task<bool> WaitForProfileVisibilityAsync(Guid userId, ProfileVisibility expected)
    {
        for (int attempt = 0; attempt < PollAttempts; attempt++)
        {
            if (await ReadProfileVisibilityAsync(userId) == expected)
            {
                return true;
            }

            await Task.Delay(PollInterval);
        }

        return false;
    }

    public async Task<int> CountFollowsAsync(Guid followerId, Guid followeeId)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();

        return await context.Follows.AsNoTracking()
            .CountAsync(follow => follow.FollowerId == followerId && follow.FolloweeId == followeeId);
    }

    public async Task<int> CountBlocksAsync(Guid blockerId, Guid blockedId)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();

        return await context.Blocks.AsNoTracking()
            .CountAsync(block => block.BlockerId == blockerId && block.BlockedId == blockedId);
    }

    public async Task<FollowStatus?> ReadFollowStatusAsync(Guid followerId, Guid followeeId)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();

        return await context.Follows.AsNoTracking()
            .Where(follow => follow.FollowerId == followerId && follow.FolloweeId == followeeId)
            .Select(follow => (FollowStatus?)follow.Status)
            .FirstOrDefaultAsync();
    }

    public async Task<FeedAscent?> ReadFeedAscentAsync(Guid ascentId)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();

        return await context.FeedAscents.AsNoTracking().FirstOrDefaultAsync(ascent => ascent.Id == ascentId);
    }

    public async Task<bool> WaitForFeedAscentAsync(Guid ascentId, Func<FeedAscent, bool> condition)
    {
        for (int attempt = 0; attempt < PollAttempts; attempt++)
        {
            FeedAscent? ascent = await ReadFeedAscentAsync(ascentId);

            if (ascent is not null && condition(ascent))
            {
                return true;
            }

            await Task.Delay(PollInterval);
        }

        return false;
    }

    public async Task<int> CountKudosAsync(Guid ascentId)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();

        return await context.Kudos.AsNoTracking().CountAsync(kudo => kudo.AscentId == ascentId);
    }

    public async Task<bool> WaitForKudoCountAsync(Guid ascentId, int expected)
    {
        for (int attempt = 0; attempt < PollAttempts; attempt++)
        {
            if (await CountKudosAsync(ascentId) == expected)
            {
                return true;
            }

            await Task.Delay(PollInterval);
        }

        return false;
    }

    public async Task<int> CountCommentsAsync(Guid? ascentId = null, Guid? authorId = null)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();

        return await context.Comments.AsNoTracking().CountAsync(comment =>
            (ascentId == null || comment.AscentId == ascentId) && (authorId == null || comment.AuthorId == authorId));
    }

    public async Task<bool> WaitForCommentCountAsync(int expected, Guid? ascentId = null, Guid? authorId = null)
    {
        for (int attempt = 0; attempt < PollAttempts; attempt++)
        {
            if (await CountCommentsAsync(ascentId, authorId) == expected)
            {
                return true;
            }

            await Task.Delay(PollInterval);
        }

        return false;
    }

    public async Task<string?> ReadClubAvatarAsync(Guid clubId)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();

        return await context.Clubs.AsNoTracking()
            .Where(club => club.Id == clubId)
            .Select(club => club.AvatarPublicId)
            .SingleOrDefaultAsync();
    }

    public async Task<Guid> SeedChallengeAsync(ChallengeGoal goal, DateOnly? month = null)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();
        DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);
        DateOnly target = month ?? today;
        Challenge challenge = Challenge.Publish(
            new ChallengeDraft(target.Year, target.Month, goal, Guid.CreateVersion7(), DateTime.UtcNow), today).Value;

        context.Challenges.Add(challenge);
        await context.SaveChangesAsync();

        return challenge.Id;
    }

    public async Task ExecuteSqlAsync(string sql)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();

        await context.Database.ExecuteSqlRawAsync(sql);
    }

    public async Task<IReadOnlyList<string>> ExplainFeedAsync(Guid viewerId, int limit)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        await using System.Data.Common.DbCommand command = await CommandAsync(scope);
        command.CommandText = ExplainFeedSql;
        AddParameter(command, "viewer", viewerId);
        AddParameter(command, "limit", limit);

        return await ReadPlanAsync(command);
    }

    public async Task<IReadOnlyList<string>> ExplainSuggestionsAsync(Guid userId)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        await using System.Data.Common.DbCommand command = await CommandAsync(scope);
        command.CommandText = ExplainSuggestionsSql;
        AddParameter(command, "me", userId);

        return await ReadPlanAsync(command);
    }

    private static async Task<System.Data.Common.DbCommand> CommandAsync(AsyncServiceScope scope)
    {
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();
        System.Data.Common.DbConnection connection = context.Database.GetDbConnection();
        await connection.OpenAsync();

        return connection.CreateCommand();
    }

    private static async Task<IReadOnlyList<string>> ReadPlanAsync(System.Data.Common.DbCommand command)
    {
        await using System.Data.Common.DbDataReader reader = await command.ExecuteReaderAsync();
        List<string> plan = [];

        while (await reader.ReadAsync())
        {
            plan.Add(reader.GetString(0));
        }

        return plan;
    }

    private static void AddParameter(System.Data.Common.DbCommand command, string name, object value)
    {
        System.Data.Common.DbParameter parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }

    public async Task<int> CountFollowAcceptedOutboxMessagesAsync(Guid followerId, Guid followeeId)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();

        return await FollowAcceptedMessages(context, followerId, followeeId).CountAsync();
    }

    public async Task<bool> WaitForPublishedFollowAcceptedAsync(Guid followerId, Guid followeeId)
    {
        for (int attempt = 0; attempt < PollAttempts; attempt++)
        {
            if (await CountPublishedFollowAcceptedAsync(followerId, followeeId) > 0)
            {
                return true;
            }

            await Task.Delay(PollInterval);
        }

        return false;
    }

    public async Task PublishUserDeletedAsync(UserDeleted message)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        IPublishEndpoint publishEndpoint = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();

        await publishEndpoint.Publish(message);
    }

    public async Task<int> CountSuggestionRowsAsync(Guid userId)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();
        int dismissals = await context.SuggestionDismissals.AsNoTracking()
            .CountAsync(dismissal => dismissal.UserId == userId || dismissal.DismissedUserId == userId);

        return dismissals + await context.SuggestionOptOuts.AsNoTracking().CountAsync(optOut => optOut.Id == userId);
    }

    public async Task<int> CountTombstonesAsync(Guid userId)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();

        return await context.DeletedUsers.AsNoTracking().CountAsync(deleted => deleted.Id == userId);
    }

    public async Task<bool> WaitForTombstoneAsync(Guid userId)
    {
        for (int attempt = 0; attempt < PollAttempts; attempt++)
        {
            if (await CountTombstonesAsync(userId) > 0)
            {
                return true;
            }

            await Task.Delay(PollInterval);
        }

        return false;
    }

    private async Task<int> CountPublishedFollowAcceptedAsync(Guid followerId, Guid followeeId)
    {
        await using AsyncServiceScope scope = Services.CreateAsyncScope();
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();

        return await FollowAcceptedMessages(context, followerId, followeeId)
            .CountAsync(message => message.ProcessedAtUtc != null && message.Error == null);
    }

    private static IQueryable<OutboxMessage> FollowAcceptedMessages(
        SocialDbContext context,
        Guid followerId,
        Guid followeeId)
    {
        string follower = followerId.ToString();
        string followee = followeeId.ToString();

        return context.Set<OutboxMessage>().AsNoTracking().Where(message =>
            message.Type.Contains("FollowAcceptedDomainEvent")
            && message.Content.Contains(follower)
            && message.Content.Contains(followee));
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, configuration) =>
            configuration.AddInMemoryCollection(BuildSettings()));

        builder.ConfigureTestServices(services =>
        {
            services.Configure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, ConfigureTestJwtBearer);
            services.RemoveAll<INoticeMailSender>();
            services.AddSingleton<INoticeMailSender>(MailSender);
            services.RemoveAll<IClubAvatarStorage>();
            services.AddSingleton<IClubAvatarStorage>(ClubAvatarStorage);
            services.RemoveAll<IPushSender>();
            services.AddSingleton<IPushSender>(PushSender);
        });
    }

    private void ConfigureTestJwtBearer(JwtBearerOptions options)
    {
        options.Authority = null;
        options.RequireHttpsMetadata = false;
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = TestTokenSigning.Issuer,
            ValidateAudience = true,
            ValidAudiences = [TestTokenSigning.Audience],
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = _tokenSigning.PublicKey,
            NameClaimType = "sub",
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    }

    private Dictionary<string, string?> BuildSettings()
    {
        Uri rabbitUri = new(_rabbitMq.GetConnectionString());
        string[] credentials = rabbitUri.UserInfo.Split(':');

        return new Dictionary<string, string?>
        {
            ["ConnectionStrings:SocialDatabase"] = _postgres.GetConnectionString(),
            ["Messaging:Host"] = rabbitUri.Host,
            ["Messaging:Port"] = rabbitUri.Port.ToString(CultureInfo.InvariantCulture),
            ["Messaging:Username"] = credentials[0],
            ["Messaging:Password"] = credentials[1],
            ["Messaging:VirtualHost"] = "/",
            ["Outbox:PollingInterval"] = "00:00:01",
            ["Outbox:RetryBackoffBase"] = "00:00:01",
            ["Outbox:RetryBackoffCap"] = "00:00:01",
            ["Cloudinary:CloudName"] = "test",
            ["Cloudinary:ApiKey"] = "test",
            ["Cloudinary:ApiSecret"] = "test",
            ["Cloudinary:AuthTokenKey"] = "00112233445566778899aabbccddeeff",
            ["ClubAvatarSweep:Enabled"] = "false",
            ["Jwt:Issuer"] = TestTokenSigning.Issuer,
            ["Jwt:Audiences:0"] = TestTokenSigning.Audience
        };
    }

    async Task IAsyncLifetime.InitializeAsync()
    {
        await _postgres.StartAsync();
        await _rabbitMq.StartAsync();

        using IServiceScope scope = Services.CreateScope();
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();
        await context.Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        _tokenSigning.Dispose();
        await _postgres.DisposeAsync();
        await _rabbitMq.DisposeAsync();
        await base.DisposeAsync();
    }
}
