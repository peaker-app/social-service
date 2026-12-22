using System.Net;
using FluentAssertions;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class TokenAudienceTests(SocialServiceApiFactory factory)
{
    private static readonly Uri ExportRoute = new("/api/social/me/export", UriKind.Relative);

    [Fact]
    public async Task ProtectedRoute_WithATokenIssuedForThisService_IsAccepted()
    {
        using HttpClient client = factory.CreateClientWithAudience(Guid.CreateVersion7(), "peaker-social");

        using HttpResponseMessage response = await client.GetAsync(ExportRoute);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task ProtectedRoute_WithATokenIssuedForAnotherService_Returns401()
    {
        using HttpClient client = factory.CreateClientWithAudience(Guid.CreateVersion7(), "peaker-account");

        using HttpResponseMessage response = await client.GetAsync(ExportRoute);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task ProtectedRoute_WithoutToken_Returns401()
    {
        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response = await client.GetAsync(ExportRoute);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
