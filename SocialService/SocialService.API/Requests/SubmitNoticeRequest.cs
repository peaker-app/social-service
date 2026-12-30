using SocialService.Application.Moderation.SubmitNotice;

namespace SocialService.API.Requests;

public sealed record SubmitNoticeRequest(
    string? Name,
    string? Email,
    string? ContentUrl,
    string? Reason,
    string? Explanation,
    bool GoodFaith,
    string? Locale)
{
    public SubmitNoticeCommand ToCommand() => new(Name, Email, ContentUrl, Reason, Explanation, GoodFaith, Locale);
}
