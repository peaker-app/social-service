using System.Text.Json;
using System.Text.Json.Serialization;
using SocialService.Domain.Moderation;

namespace SocialService.Application.Moderation.ModerateContent;

public sealed record ModerationDecisionPayload(
    ModerationTargetType TargetType,
    Guid TargetId,
    Guid? AscentId,
    ModerationActionType Action,
    ReportReason Reason,
    string Statement,
    DecisionOrigin Origin,
    DateTime DecidedAtUtc)
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public static ModerationDecisionPayload From(ModerationAction action, Guid? ascentId, Report? report) =>
        new(
            action.TargetType,
            action.TargetId,
            ascentId,
            action.Action,
            action.Reason,
            action.Statement,
            OriginOf(report),
            action.OccurredAtUtc);

    public string ToJson() => JsonSerializer.Serialize(this, SerializerOptions);

    private static DecisionOrigin OriginOf(Report? report) => report switch
    {
        null => DecisionOrigin.OwnInitiative,
        { IsExternalNotice: true } => DecisionOrigin.ExternalNotice,
        _ => DecisionOrigin.UserReport
    };
}
