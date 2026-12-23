using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Common.Application.Pagination;
using FluentAssertions;
using SocialService.Application.Clubs;
using SocialService.Application.Clubs.UploadClubAvatar;
using SocialService.Domain.Clubs;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class ClubAvatarEndpointsTests(SocialServiceApiFactory factory)
{
    private const string ClubsRoute = "/api/social/clubs";

    private static readonly byte[] PngContent = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x01];

    [Fact]
    public async Task Upload_ByTheOwner_Returns200WithASignedUrlAndLeavesQuarantine()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync();

        HttpResponseMessage response = await UploadAsync(owner, club.Id, PngContent, "image/png");
        ClubAvatarResponse? avatar = await response.Content.ReadFromJsonAsync<ClubAvatarResponse>();

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        avatar!.AvatarUrl.Should().Contain("authenticated");
        string publicId = (await PublicIdAsync(club.Id))!;
        (await WaitAsync(() => factory.ClubAvatarStorage.ConfirmedPublicIds.Contains(publicId))).Should().BeTrue();
    }

    [Fact]
    public async Task Upload_ShowsTheAvatarInTheDetailAndInTheSearch()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync();
        (await UploadAsync(owner, club.Id, PngContent, "image/png")).EnsureSuccessStatusCode();

        ClubDetailResponse detail = (await factory.CreateClient().GetFromJsonAsync<ClubDetailResponse>($"{ClubsRoute}/{club.Slug}"))!;
        PagedResult<ClubCardResponse> found =
            (await factory.CreateClient().GetFromJsonAsync<PagedResult<ClubCardResponse>>($"{ClubsRoute}/search?q={club.Name}"))!;

        detail.AvatarUrl.Should().NotBeNullOrEmpty();
        found.Items.Single(card => card.Id == club.Id).AvatarUrl.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Upload_AgainReplacesAndDeletesThePreviousOne()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync();
        (await UploadAsync(owner, club.Id, PngContent, "image/png")).EnsureSuccessStatusCode();
        string first = (await PublicIdAsync(club.Id))!;

        (await UploadAsync(owner, club.Id, PngContent, "image/png")).EnsureSuccessStatusCode();

        (await PublicIdAsync(club.Id)).Should().NotBe(first);
        (await WaitAsync(() => factory.ClubAvatarStorage.DeletedPublicIds.Contains(first))).Should().BeTrue();
    }

    [Fact]
    public async Task Remove_ClearsItAndDeletesTheAsset()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync();
        (await UploadAsync(owner, club.Id, PngContent, "image/png")).EnsureSuccessStatusCode();
        string publicId = (await PublicIdAsync(club.Id))!;
        using HttpClient client = factory.CreateAuthenticatedClient(owner);

        (await client.DeleteAsync($"{ClubsRoute}/{club.Id}/avatar")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await PublicIdAsync(club.Id)).Should().BeNull();
        (await WaitAsync(() => factory.ClubAvatarStorage.DeletedPublicIds.Contains(publicId))).Should().BeTrue();
    }

    [Fact]
    public async Task DeletingTheClub_DeletesItsAvatar()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync();
        (await UploadAsync(owner, club.Id, PngContent, "image/png")).EnsureSuccessStatusCode();
        string publicId = (await PublicIdAsync(club.Id))!;
        using HttpClient client = factory.CreateAuthenticatedClient(owner);

        (await client.DeleteAsync($"{ClubsRoute}/{club.Id}")).EnsureSuccessStatusCode();

        (await WaitAsync(() => factory.ClubAvatarStorage.DeletedPublicIds.Contains(publicId))).Should().BeTrue();
    }

    [Fact]
    public async Task Upload_ByAPlainMemberOrAStranger_Is404()
    {
        (_, ClubDetailResponse club) = await ClubAsync();
        Guid member = Guid.CreateVersion7();
        using HttpClient memberClient = factory.CreateAuthenticatedClient(member);
        (await memberClient.PostAsync($"{ClubsRoute}/{club.Id}/members", null)).EnsureSuccessStatusCode();

        (await UploadAsync(member, club.Id, PngContent, "image/png")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await UploadAsync(Guid.CreateVersion7(), club.Id, PngContent, "image/png")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Upload_AnUnsupportedFormat_Is400()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync();

        HttpResponseMessage response = await UploadAsync(owner, club.Id, "GIF89a"u8.ToArray(), "image/gif");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Club.AvatarFormatNotSupported");
    }

    [Fact]
    public async Task Upload_TooLarge_Is400()
    {
        (Guid owner, ClubDetailResponse club) = await ClubAsync();
        byte[] content = new byte[ClubAvatarConstraints.MaxSizeBytes + 1];
        PngContent.CopyTo(content, 0);

        HttpResponseMessage response = await UploadAsync(owner, club.Id, content, "image/png");

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync()).Should().Contain("Club.AvatarTooLarge");
    }

    private async Task<(Guid Owner, ClubDetailResponse Club)> ClubAsync()
    {
        Guid owner = Guid.CreateVersion7();
        using HttpClient client = factory.CreateAuthenticatedClient(owner);
        HttpResponseMessage response = await client.PostAsJsonAsync(ClubsRoute, new
        {
            name = $"Avatar {Guid.NewGuid():N}"[..20],
            visibility = "Public",
            joinPolicy = "Open"
        });
        response.EnsureSuccessStatusCode();

        return (owner, (await response.Content.ReadFromJsonAsync<ClubDetailResponse>())!);
    }

    private async Task<HttpResponseMessage> UploadAsync(Guid user, Guid clubId, byte[] content, string contentType)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(user);
        using MultipartFormDataContent form = [];
        ByteArrayContent file = new(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", "avatar.png");

        return await client.PostAsync($"{ClubsRoute}/{clubId}/avatar", form);
    }

    private Task<string?> PublicIdAsync(Guid clubId) => factory.ReadClubAvatarAsync(clubId);

    private static async Task<bool> WaitAsync(Func<bool> condition)
    {
        for (int attempt = 0; attempt < 40; attempt++)
        {
            if (condition())
            {
                return true;
            }

            await Task.Delay(250);
        }

        return false;
    }
}
