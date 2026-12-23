using Common.Application.Messaging;

namespace SocialService.Application.Moderation.SubmitNotice;

public sealed record SubmitNoticeCommand(
    string? Name,
    string? Email,
    string? ContentUrl,
    string? Reason,
    string? Explanation,
    bool GoodFaith,
    string? Locale) : ICommand<NoticeReceivedResponse>;
