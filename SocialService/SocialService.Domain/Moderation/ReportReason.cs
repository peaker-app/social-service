namespace SocialService.Domain.Moderation;

public enum ReportReason
{
    Spam = 0,
    Harassment = 1,
    HateSpeech = 2,
    Violence = 3,
    SexualContent = 4,
    IllegalContent = 5,
    IntellectualProperty = 6,
    PersonalData = 7,
    Other = 8
}
