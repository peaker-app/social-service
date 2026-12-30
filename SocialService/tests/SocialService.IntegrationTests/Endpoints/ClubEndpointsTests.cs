using System.Net;
using System.Net.Http.Json;
using Common.Application.Pagination;
using FluentAssertions;
using SocialService.Application.Clubs;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class ClubEndpointsTests(SocialServiceApiFactory factory)
{
    private const string ClubsRoute = "/api/social/clubs";

    [Fact]
    public async Task Create_Returns201WithTheOwnerDetailAndADerivedSlug()
    {
        string token = Token();
        Guid owner = Guid.CreateVersion7();

        HttpResponseMessage response = await CreateAsync(owner, new { name = $"Montañeros de Ávila {token}", visibility = "Public", joinPolicy = "Open" });
        ClubDetailResponse? club = await response.Content.ReadFromJsonAsync<ClubDetailResponse>();

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        club.Should().BeEquivalentTo(new
        {
            Slug = $"montaneros-de-avila-{token}",
            MyRole = "Owner",
            MyStatus = "Active",
            MemberCount = 1,
            IsCardOnly = false,
            IsHidden = false
        });
    }

    [Fact]
    public async Task Create_TheSameNameWithOtherCaseAndAccents_Returns409NameTaken()
    {
        string token = Token();
        await CreatedAsync(Guid.CreateVersion7(), $"Montañeros de Ávila {token}");

        HttpResponseMessage response = await CreateAsync(Guid.CreateVersion7(), new
        {
            name = $"MONTANEROS DE AVILA {token}",
            slug = $"otro-{token}",
            visibility = "Public",
            joinPolicy = "Open"
        });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Club.NameTaken");
    }

    [Fact]
    public async Task Create_ATakenSlug_Returns409SlugTaken()
    {
        string token = Token();
        await CreatedAsync(Guid.CreateVersion7(), $"Primero {token}", $"club-{token}");

        HttpResponseMessage response = await CreateAsync(Guid.CreateVersion7(), new
        {
            name = $"Segundo {token}",
            slug = $"club-{token}",
            visibility = "Public",
            joinPolicy = "Open"
        });

        (await response.Content.ReadAsStringAsync()).Should().Contain("Club.SlugTaken");
    }

    [Fact]
    public async Task Create_TheEleventh_Returns409OwnedLimitReached()
    {
        Guid owner = Guid.CreateVersion7();
        string token = Token();

        for (int index = 0; index < 10; index++)
        {
            await CreatedAsync(owner, $"Club {index} {token}");
        }

        HttpResponseMessage response = await CreateAsync(owner, new { name = $"Club 10 {token}", visibility = "Public", joinPolicy = "Open" });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Club.OwnedLimitReached");
    }

    [Fact]
    public async Task Create_PrivateAndOpen_Returns400PrivateRequiresRequest()
    {
        HttpResponseMessage response = await CreateAsync(Guid.CreateVersion7(), new { name = $"Privado {Token()}", visibility = "Private", joinPolicy = "Open" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Club.PrivateRequiresRequest");
    }

    [Fact]
    public async Task Create_WithAnUnknownVisibility_Returns400OnTheField()
    {
        HttpResponseMessage response = await CreateAsync(Guid.CreateVersion7(), new { name = $"Raro {Token()}", visibility = "Secret", joinPolicy = "Open" });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("visibility");
    }

    [Fact]
    public async Task Create_WithoutToken_Returns401()
    {
        using HttpClient anonymous = factory.CreateClient();

        HttpResponseMessage response = await anonymous.PostAsJsonAsync(ClubsRoute, new { name = "Anónimo", visibility = "Public", joinPolicy = "Open" });

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Update_ByTheOwner_ChangesTheSlugAndTheOldOneStopsWorking()
    {
        Guid owner = Guid.CreateVersion7();
        string token = Token();
        ClubDetailResponse club = await CreatedAsync(owner, $"Cumbres {token}");
        using HttpClient client = factory.CreateAuthenticatedClient(owner);

        HttpResponseMessage response = await client.PutAsJsonAsync($"{ClubsRoute}/{club.Id}", new
        {
            name = $"Cumbres del Norte {token}",
            slug = $"norte-{token}",
            description = "Salidas los domingos",
            visibility = "Private",
            joinPolicy = "Request"
        });

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await factory.CreateClient().GetAsync($"{ClubsRoute}/{club.Slug}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        ClubDetailResponse updated = (await client.GetFromJsonAsync<ClubDetailResponse>($"{ClubsRoute}/norte-{token}"))!;
        updated.Should().BeEquivalentTo(new { Description = "Salidas los domingos", Visibility = "Private", JoinPolicy = "Request" });
    }

    [Fact]
    public async Task Update_ByAStranger_Returns404()
    {
        ClubDetailResponse club = await CreatedAsync(Guid.CreateVersion7(), $"Ajeno {Token()}");
        using HttpClient client = factory.CreateAuthenticatedClient(Guid.CreateVersion7());

        HttpResponseMessage response = await client.PutAsJsonAsync($"{ClubsRoute}/{club.Id}", new { name = "Robado", visibility = "Public", joinPolicy = "Open" });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_ByTheOwner_Returns204AndTheClubIsGone()
    {
        Guid owner = Guid.CreateVersion7();
        ClubDetailResponse club = await CreatedAsync(owner, $"Efímero {Token()}");
        using HttpClient stranger = factory.CreateAuthenticatedClient(Guid.CreateVersion7());
        using HttpClient client = factory.CreateAuthenticatedClient(owner);

        (await stranger.DeleteAsync($"{ClubsRoute}/{club.Id}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await client.DeleteAsync($"{ClubsRoute}/{club.Id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await factory.CreateClient().GetAsync($"{ClubsRoute}/{club.Slug}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Get_APrivateClub_IsACardForStrangersAndFullForItsOwner()
    {
        Guid owner = Guid.CreateVersion7();
        ClubDetailResponse club = await CreatedAsync(owner, $"Secreto {Token()}", visibility: "Private", joinPolicy: "Request", description: "Solo socios");

        ClubDetailResponse forStranger = (await factory.CreateClient().GetFromJsonAsync<ClubDetailResponse>($"{ClubsRoute}/{club.Slug}"))!;
        using HttpClient ownerClient = factory.CreateAuthenticatedClient(owner);
        ClubDetailResponse forOwner = (await ownerClient.GetFromJsonAsync<ClubDetailResponse>($"{ClubsRoute}/{club.Slug}"))!;

        forStranger.Should().BeEquivalentTo(new { IsCardOnly = true, Description = (string?)null, MyRole = (string?)null, MemberCount = 1 });
        forOwner.Should().BeEquivalentTo(new { IsCardOnly = false, Description = "Solo socios", MyRole = "Owner" });
    }

    [Fact]
    public async Task Get_AHiddenClub_Is404ExceptForItsOwner()
    {
        Guid owner = Guid.CreateVersion7();
        ClubDetailResponse club = await CreatedAsync(owner, $"Oculto {Token()}");
        await factory.ExecuteSqlAsync($"UPDATE clubs SET moderation_status = 'Hidden' WHERE id = '{club.Id}'");
        using HttpClient ownerClient = factory.CreateAuthenticatedClient(owner);

        (await factory.CreateClient().GetAsync($"{ClubsRoute}/{club.Slug}")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        ClubDetailResponse forOwner = (await ownerClient.GetFromJsonAsync<ClubDetailResponse>($"{ClubsRoute}/{club.Slug}"))!;
        forOwner.IsHidden.Should().BeTrue();
    }

    [Fact]
    public async Task Search_IgnoresCaseAndAccentsIncludesPrivateAndSkipsHidden()
    {
        string token = Token();
        ClubDetailResponse open = await CreatedAsync(Guid.CreateVersion7(), $"Ávila {token} Abierto");
        ClubDetailResponse closed = await CreatedAsync(Guid.CreateVersion7(), $"Ávila {token} Cerrado", visibility: "Private", joinPolicy: "Request");
        ClubDetailResponse hidden = await CreatedAsync(Guid.CreateVersion7(), $"Ávila {token} Oculto");
        await factory.ExecuteSqlAsync($"UPDATE clubs SET moderation_status = 'Hidden' WHERE id = '{hidden.Id}'");

        PagedResult<ClubCardResponse> found = await SearchAsync($"q=AVILA%20{token.ToUpperInvariant()}");

        found.Items.Select(card => card.Id).Should().BeEquivalentTo([open.Id, closed.Id]);
        found.Items.Single(card => card.Id == closed.Id).Visibility.Should().Be("Private");
    }

    [Fact]
    public async Task Search_WithoutTerm_ListsOnlyPublicClubs()
    {
        PagedResult<ClubCardResponse> found = await SearchAsync("size=100");

        found.Items.Should().OnlyContain(card => card.Visibility == "Public");
    }

    [Fact]
    public async Task Search_TreatsLikeWildcardsLiterally()
    {
        await CreatedAsync(Guid.CreateVersion7(), $"Cien por cien {Token()}");

        PagedResult<ClubCardResponse> found = await SearchAsync("q=%25%25%25");

        found.Items.Should().BeEmpty();
    }

    private static string Token() => Guid.NewGuid().ToString("N")[..8];

    private async Task<HttpResponseMessage> CreateAsync(Guid owner, object body)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(owner);

        return await client.PostAsJsonAsync(ClubsRoute, body);
    }

    private async Task<ClubDetailResponse> CreatedAsync(
        Guid owner,
        string name,
        string? slug = null,
        string visibility = "Public",
        string joinPolicy = "Open",
        string? description = null)
    {
        HttpResponseMessage response = await CreateAsync(owner, new { name, slug, description, visibility, joinPolicy });
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<ClubDetailResponse>())!;
    }

    private async Task<PagedResult<ClubCardResponse>> SearchAsync(string query)
    {
        HttpResponseMessage response = await factory.CreateClient().GetAsync($"{ClubsRoute}/search?{query}");
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<PagedResult<ClubCardResponse>>())!;
    }
}
