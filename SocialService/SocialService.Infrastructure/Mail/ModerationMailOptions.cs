using System.ComponentModel.DataAnnotations;

namespace SocialService.Infrastructure.Mail;

public sealed class ModerationMailOptions
{
    public const string SectionName = "Moderation:Mail";

    [Required]
    [EmailAddress]
    public string FromAddress { get; init; } = "no-reply@peaker.io";

    [Required]
    public string FromName { get; init; } = "Peaker";

    public string? ReplyToAddress { get; init; }

    public bool HasValidReplyTo =>
        string.IsNullOrWhiteSpace(ReplyToAddress) || MimeKit.MailboxAddress.TryParse(ReplyToAddress, out _);
}
