using System.Net;
using FluentAssertions;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class HealthEndpointTests(SocialServiceApiFactory factory)
{
    [Fact]
    public async Task Liveness_RespondsOk()
    {
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync(new Uri("/health/live", UriKind.Relative));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
