namespace SocialService.Application.Abstractions;

public sealed record PushMessage(string Token, string Title, string Body, IReadOnlyDictionary<string, string> Data);
