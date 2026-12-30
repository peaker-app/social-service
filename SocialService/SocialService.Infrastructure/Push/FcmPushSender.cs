using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using SocialService.Application.Abstractions;

namespace SocialService.Infrastructure.Push;

internal sealed class FcmPushSender(HttpClient httpClient, IFcmAccessTokenSource tokenSource, IOptions<PushOptions> options) : IPushSender
{
    private static readonly string[] GoneStatuses = ["UNREGISTERED", "INVALID_ARGUMENT"];

    public async Task<PushOutcome> SendAsync(PushMessage message, CancellationToken cancellationToken)
    {
        using HttpRequestMessage request = new(HttpMethod.Post, $"https://fcm.googleapis.com/v1/projects/{options.Value.ProjectId}/messages:send")
        {
            Content = JsonContent.Create(BodyOf(message))
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await tokenSource.GetAsync(cancellationToken));

        using HttpResponseMessage response = await httpClient.SendAsync(request, cancellationToken);

        if (response.IsSuccessStatusCode)
        {
            return PushOutcome.Delivered;
        }

        return await IsTokenGoneAsync(response, cancellationToken)
            ? PushOutcome.TokenGone
            : throw new HttpRequestException($"FCM rechazó el envío con {(int)response.StatusCode}.", null, response.StatusCode);
    }

    private static object BodyOf(PushMessage message) => new
    {
        message = new
        {
            token = message.Token,
            notification = new { title = message.Title, body = message.Body },
            data = message.Data,
            android = new { priority = "high" }
        }
    };

    private static async Task<bool> IsTokenGoneAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.StatusCode is not (HttpStatusCode.NotFound or HttpStatusCode.BadRequest))
        {
            return false;
        }

        using JsonDocument document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));

        return document.RootElement.TryGetProperty("error", out JsonElement error)
            && error.TryGetProperty("status", out JsonElement status)
            && GoneStatuses.Contains(status.GetString());
    }
}
