using System.Net;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.Options;
using SocialService.Application.Abstractions;
using SocialService.Infrastructure.Push;
using Xunit;

namespace SocialService.IntegrationTests.ExternalServices;

public sealed class FcmPushSenderTests
{
    private static readonly PushMessage Message = new(
        "device-token",
        "Peaker",
        "Bea ha dado kudos a tu ascensión a Aneto",
        new Dictionary<string, string> { ["path"] = "/ascents/a-1" });

    [Fact]
    public async Task SendAsync_Accepted_PostsTheMessageWithTheBearerToken()
    {
        RecordingHandler handler = new(HttpStatusCode.OK, "{\"name\":\"projects/peaker/messages/1\"}");

        PushOutcome outcome = await SenderWith(handler).SendAsync(Message, CancellationToken.None);

        outcome.Should().Be(PushOutcome.Delivered);
        handler.Request!.RequestUri!.ToString().Should().Be("https://fcm.googleapis.com/v1/projects/peaker-test/messages:send");
        handler.Request.Headers.Authorization!.ToString().Should().Be("Bearer access-token");
        using JsonDocument body = JsonDocument.Parse(handler.Body!);
        JsonElement message = body.RootElement.GetProperty("message");
        message.GetProperty("token").GetString().Should().Be("device-token");
        message.GetProperty("notification").GetProperty("body").GetString().Should().Be(Message.Body);
        message.GetProperty("data").GetProperty("path").GetString().Should().Be("/ascents/a-1");
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound, "UNREGISTERED")]
    [InlineData(HttpStatusCode.BadRequest, "INVALID_ARGUMENT")]
    public async Task SendAsync_TokenNoLongerValid_IsTokenGone(HttpStatusCode status, string reason)
    {
        RecordingHandler handler = new(status, $"{{\"error\":{{\"code\":{(int)status},\"status\":\"{reason}\"}}}}");

        (await SenderWith(handler).SendAsync(Message, CancellationToken.None)).Should().Be(PushOutcome.TokenGone);
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "{\"error\":{\"status\":\"RESOURCE_EXHAUSTED\"}}")]
    [InlineData(HttpStatusCode.ServiceUnavailable, "{\"error\":{\"status\":\"UNAVAILABLE\"}}")]
    [InlineData(HttpStatusCode.BadRequest, "{\"error\":{\"status\":\"FAILED_PRECONDITION\"}}")]
    public async Task SendAsync_TransientOrUnexpectedFailure_ThrowsSoTheOutboxRetries(HttpStatusCode status, string body)
    {
        RecordingHandler handler = new(status, body);

        Func<Task> send = () => SenderWith(handler).SendAsync(Message, CancellationToken.None);

        await send.Should().ThrowAsync<HttpRequestException>();
    }

    [Fact]
    public void PushOptions_NeedBothTheProjectAndTheServiceAccount()
    {
        new PushOptions().IsConfigured.Should().BeFalse();
        new PushOptions { ProjectId = "peaker" }.IsConfigured.Should().BeFalse();
        new PushOptions { ProjectId = "peaker", ServiceAccountJson = "{}" }.IsConfigured.Should().BeTrue();
    }

    [Fact]
    public async Task DisabledPushSender_DoesNothingAndReportsDelivered()
    {
        (await new DisabledPushSender().SendAsync(Message, CancellationToken.None)).Should().Be(PushOutcome.Delivered);
    }

    private static FcmPushSender SenderWith(RecordingHandler handler) =>
        new(new HttpClient(handler), new FixedTokenSource(), Options.Create(new PushOptions { ProjectId = "peaker-test", ServiceAccountJson = "{}" }));

    private sealed class FixedTokenSource : IFcmAccessTokenSource
    {
        public Task<string> GetAsync(CancellationToken cancellationToken) => Task.FromResult("access-token");
    }

    private sealed class RecordingHandler(HttpStatusCode status, string responseBody) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        public string? Body { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            Body = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);

            return new HttpResponseMessage(status) { Content = new StringContent(responseBody, Encoding.UTF8, "application/json") };
        }
    }
}
