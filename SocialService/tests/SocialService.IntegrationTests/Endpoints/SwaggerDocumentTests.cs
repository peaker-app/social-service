using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class SwaggerDocumentTests(SocialServiceApiFactory factory)
{
    [Fact]
    public async Task Document_IsTitledAfterItsOwnService()
    {
        using JsonDocument document = await ReadDocumentAsync();

        document.RootElement.GetProperty("info").GetProperty("title").GetString()
            .Should().Be("social-service");
    }

    [Fact]
    public async Task Document_DeclaresARelativeServerSoItWorksBehindTheGateway()
    {
        using JsonDocument document = await ReadDocumentAsync();

        document.RootElement.GetProperty("servers")[0].GetProperty("url").GetString()
            .Should().Be("/");
    }

    [Fact]
    public async Task AuthorizedOperation_RequiresTheBearerScheme()
    {
        using JsonDocument document = await ReadDocumentAsync();

        JsonElement export = document.RootElement
            .GetProperty("paths").GetProperty("/api/social/me/export").GetProperty("get");

        export.GetProperty("security")[0].TryGetProperty("Bearer", out _).Should().BeTrue();
    }

    private async Task<JsonDocument> ReadDocumentAsync()
    {
        using HttpClient client = factory.CreateClient();

        return JsonDocument.Parse(await client.GetStringAsync(new Uri("/swagger/v1/swagger.json", UriKind.Relative)));
    }
}
