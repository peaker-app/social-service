using System.Net.Http.Json;
using FluentAssertions;
using SocialService.Application.Users.ExportMySocialData;
using SocialService.Domain.Profiles;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class ExportMySocialDataEndpointTests(SocialServiceApiFactory factory)
{
    [Fact]
    public async Task ExportMine_IncludesWhoIFollowWhoAsksToFollowMeAndWhoIBlocked()
    {
        Guid me = Guid.CreateVersion7();
        Guid followed = Guid.CreateVersion7();
        Guid requester = Guid.CreateVersion7();
        Guid blocked = Guid.CreateVersion7();
        await factory.SeedProfileAsync(me, ProfileVisibility.Private);
        await factory.SeedProfileAsync(blocked, ProfileVisibility.Public);
        await factory.SeedProfileAsync(followed, ProfileVisibility.Public);
        using HttpClient myClient = factory.CreateAuthenticatedClient(me);
        using HttpClient requesterClient = factory.CreateAuthenticatedClient(requester);
        (await myClient.PostAsJsonAsync("/api/social/follows", new { userId = followed })).EnsureSuccessStatusCode();
        (await requesterClient.PostAsJsonAsync("/api/social/follows", new { userId = me })).EnsureSuccessStatusCode();
        (await myClient.PostAsJsonAsync("/api/social/blocks", new { userId = blocked })).EnsureSuccessStatusCode();

        SocialExportResponse? export =
            await myClient.GetFromJsonAsync<SocialExportResponse>(new Uri("/api/social/me/export", UriKind.Relative));

        export.Should().BeEquivalentTo(new
        {
            UserId = me,
            Following = new[] { new { UserId = followed } },
            ReceivedRequests = new[] { new { UserId = requester } },
            Followers = Array.Empty<object>(),
            SentRequests = Array.Empty<object>(),
            Blocks = new[] { new { UserId = blocked } }
        });
    }
}
