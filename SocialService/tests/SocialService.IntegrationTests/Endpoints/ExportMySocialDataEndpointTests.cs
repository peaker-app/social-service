using System.Net.Http.Json;
using FluentAssertions;
using SocialService.Application.Users.ExportMySocialData;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class ExportMySocialDataEndpointTests(SocialServiceApiFactory factory)
{
    [Fact]
    public async Task ExportMine_ReturnsTheExportOfTheUserInTheToken()
    {
        Guid userId = Guid.CreateVersion7();
        using HttpClient client = factory.CreateClientWithAudience(userId, "peaker-social");

        SocialExportResponse? export =
            await client.GetFromJsonAsync<SocialExportResponse>(new Uri("/api/social/me/export", UriKind.Relative));

        export.Should().Be(new SocialExportResponse(userId));
    }
}
