using System.Net;
using System.Net.Http.Json;
using Common.Contracts.Profiles;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SocialService.Application.Abstractions;
using SocialService.Application.Users.ExportMySocialData;
using SocialService.Domain.Profiles;
using SocialService.Domain.PushDevices;
using SocialService.Infrastructure.Persistence;
using Xunit;

namespace SocialService.IntegrationTests.Endpoints;

[Collection(nameof(SocialServiceCollection))]
public sealed class PushDeviceEndpointsTests(SocialServiceApiFactory factory)
{
    private static readonly DateTime Base = new(2026, 12, 25, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Register_Twice_KeepsOneDeviceWithTheLatestToken()
    {
        Guid user = await UserAsync();
        Guid installation = Guid.CreateVersion7();

        (await RegisterAsync(user, installation, Token())).StatusCode.Should().Be(HttpStatusCode.NoContent);
        string latest = Token();
        (await RegisterAsync(user, installation, latest, "en-GB")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        IReadOnlyList<PushDevice> devices = await DevicesOfAsync(user);
        devices.Should().ContainSingle().Which.Should().BeEquivalentTo(new { InstallationId = installation, Token = latest, Locale = "en-GB" });
    }

    [Fact]
    public async Task Register_ATokenAnotherAccountHeld_MovesItToTheNewAccount()
    {
        Guid before = await UserAsync();
        Guid after = await UserAsync();
        string token = Token();
        await RegisterAsync(before, Guid.CreateVersion7(), token);

        await RegisterAsync(after, Guid.CreateVersion7(), token);

        (await DevicesOfAsync(before)).Should().BeEmpty();
        (await DevicesOfAsync(after)).Should().ContainSingle(device => device.Token == token);
    }

    [Fact]
    public async Task Register_PastTheCap_ReplacesTheOldestDevice()
    {
        Guid user = await UserAsync();
        Guid oldest = Guid.CreateVersion7();
        await RegisterAsync(user, oldest, Token());

        for (int index = 1; index < PushDevice.MaxPerUser; index++)
        {
            await RegisterAsync(user, Guid.CreateVersion7(), Token());
        }

        await RegisterAsync(user, Guid.CreateVersion7(), Token());

        IReadOnlyList<PushDevice> devices = await DevicesOfAsync(user);
        devices.Should().HaveCount(PushDevice.MaxPerUser);
        devices.Should().NotContain(device => device.InstallationId == oldest);
    }

    [Theory]
    [InlineData("Windows", "es")]
    [InlineData("Android", "")]
    public async Task Register_WithAnUnknownPlatformOrNoLocale_IsABadRequest(string platform, string locale)
    {
        Guid user = await UserAsync();
        using HttpClient client = factory.CreateAuthenticatedClient(user);

        HttpResponseMessage response = await client.PutAsJsonAsync($"/api/social/me/push-devices/{Guid.CreateVersion7()}", new { token = Token(), platform, locale });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task PushDevices_WithoutASession_AreUnauthorized()
    {
        using HttpClient client = factory.CreateClient();

        (await client.PutAsJsonAsync($"/api/social/me/push-devices/{Guid.CreateVersion7()}", new { token = Token(), platform = "Android", locale = "es" }))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await client.DeleteAsync($"/api/social/me/push-devices/{Guid.CreateVersion7()}")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Unregister_RemovesOnlyYourOwnDevice()
    {
        Guid owner = await UserAsync();
        Guid stranger = await UserAsync();
        Guid installation = Guid.CreateVersion7();
        await RegisterAsync(owner, installation, Token());

        (await DeleteAsync(stranger, installation)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await DevicesOfAsync(owner)).Should().ContainSingle();

        (await DeleteAsync(owner, installation)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await DevicesOfAsync(owner)).Should().BeEmpty();
    }

    [Fact]
    public async Task Kudo_SendsAPushWithWhoAndWhatAndOpensTheAscent()
    {
        Guid owner = await UserAsync();
        Guid giver = await UserAsync();
        await NameAsync(giver, "Bea");
        string token = Token();
        await RegisterAsync(owner, Guid.CreateVersion7(), token, "es");
        Guid ascentId = await AscentAsync(owner);

        using HttpClient client = factory.CreateAuthenticatedClient(giver);
        (await client.PutAsync($"/api/social/ascents/{ascentId}/kudos", null)).EnsureSuccessStatusCode();

        PushMessage? push = await factory.PushSender.WaitForAsync(token);
        push.Should().NotBeNull();
        push!.Title.Should().Be("Peaker");
        push.Body.Should().Be("Bea ha dado kudos a tu ascensión a Aneto");
        push.Data["path"].Should().Be($"/ascents/{ascentId}");
    }

    [Fact]
    public async Task Push_ToAnExpiredToken_ForgetsTheDevice()
    {
        Guid owner = await UserAsync();
        Guid giver = await UserAsync();
        string token = Token();
        factory.PushSender.ExpireToken(token);
        await RegisterAsync(owner, Guid.CreateVersion7(), token, "en");
        Guid ascentId = await AscentAsync(owner);

        using HttpClient client = factory.CreateAuthenticatedClient(giver);
        (await client.PutAsync($"/api/social/ascents/{ascentId}/kudos", null)).EnsureSuccessStatusCode();

        (await factory.PushSender.WaitForAsync(token))!.Body.Should().Be("A Peaker climber gave kudos to your ascent of Aneto");
        (await WaitUntilAsync(async () => (await DevicesOfAsync(owner)).Count == 0)).Should().BeTrue();
    }

    [Fact]
    public async Task Export_ListsTheDevicesWithoutTheirToken()
    {
        Guid user = await UserAsync();
        Guid installation = Guid.CreateVersion7();
        string token = Token();
        await RegisterAsync(user, installation, token, "fr");
        using HttpClient client = factory.CreateAuthenticatedClient(user);

        HttpResponseMessage response = await client.GetAsync("/api/social/me/export");
        string raw = await response.Content.ReadAsStringAsync();
        SocialExportResponse export = (await response.Content.ReadFromJsonAsync<SocialExportResponse>())!;

        export.PushDevices.Should().ContainSingle().Which.Should().BeEquivalentTo(new { InstallationId = installation, Platform = "Android", Locale = "fr" });
        raw.Should().NotContain(token);
    }

    private static string Token() => $"fcm-{Guid.NewGuid():N}";

    private async Task<Guid> UserAsync()
    {
        Guid user = Guid.CreateVersion7();
        await factory.SeedProfileAsync(user, ProfileVisibility.Public);

        return user;
    }

    private async Task<HttpResponseMessage> RegisterAsync(Guid user, Guid installation, string token, string locale = "es")
    {
        using HttpClient client = factory.CreateAuthenticatedClient(user);

        return await client.PutAsJsonAsync($"/api/social/me/push-devices/{installation}", new { token, platform = "Android", locale });
    }

    private async Task<HttpResponseMessage> DeleteAsync(Guid user, Guid installation)
    {
        using HttpClient client = factory.CreateAuthenticatedClient(user);

        return await client.DeleteAsync($"/api/social/me/push-devices/{installation}");
    }

    private async Task<Guid> AscentAsync(Guid owner)
    {
        Guid ascentId = Guid.CreateVersion7();
        await factory.PublishAsync(FeedEvents.Registered(ascentId, owner, "Public", Base));
        await factory.WaitForFeedAscentAsync(ascentId, ascent => ascent.RegisteredAtUtc is not null);

        return ascentId;
    }

    private async Task NameAsync(Guid user, string displayName)
    {
        await factory.PublishAsync(new ProfileUpdated
        {
            MessageId = Guid.CreateVersion7(),
            OccurredAtUtc = DateTime.UtcNow,
            ProfileId = Guid.CreateVersion7(),
            UserId = user,
            DisplayName = displayName,
            Slug = $"u-{user:N}"[..20],
            Visibility = "Public"
        });
        (await WaitUntilAsync(async () => await DisplayNameOfAsync(user) == displayName)).Should().BeTrue();
    }

    private async Task<string?> DisplayNameOfAsync(Guid user)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();

        return await context.Profiles.AsNoTracking().Where(profile => profile.Id == user).Select(profile => profile.DisplayName).FirstOrDefaultAsync();
    }

    private async Task<IReadOnlyList<PushDevice>> DevicesOfAsync(Guid user)
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        SocialDbContext context = scope.ServiceProvider.GetRequiredService<SocialDbContext>();

        return await context.PushDevices.AsNoTracking().Where(device => device.UserId == user).ToListAsync();
    }

    private static async Task<bool> WaitUntilAsync(Func<Task<bool>> condition)
    {
        for (int attempt = 0; attempt < 20; attempt++)
        {
            if (await condition())
            {
                return true;
            }

            await Task.Delay(500);
        }

        return false;
    }
}
