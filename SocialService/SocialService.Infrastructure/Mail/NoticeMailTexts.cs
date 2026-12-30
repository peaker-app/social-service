using SocialService.Domain.Moderation;

namespace SocialService.Infrastructure.Mail;

internal sealed record NoticeMailTexts(
    string Greeting,
    IReadOnlyDictionary<NoticeMailKind, string> Subjects,
    IReadOnlyDictionary<NoticeMailKind, string> Bodies,
    IReadOnlyDictionary<ReportReason, string> Reasons,
    string Summary,
    string Closing)
{
    private const string SpanishLocale = "es";

    private static readonly NoticeMailTexts Spanish = new(
        "Hola, {0}:",
        new Dictionary<NoticeMailKind, string>
        {
            [NoticeMailKind.Acknowledgement] = "Hemos recibido tu aviso ({0})",
            [NoticeMailKind.ActionTaken] = "Decisión sobre tu aviso ({0})",
            [NoticeMailKind.Dismissed] = "Decisión sobre tu aviso ({0})"
        },
        new Dictionary<NoticeMailKind, string>
        {
            [NoticeMailKind.Acknowledgement] =
                "Hemos recibido tu aviso. Lo revisaremos en un plazo máximo de 72 horas y te escribiremos con la decisión.",
            [NoticeMailKind.ActionTaken] =
                "Hemos revisado tu aviso y hemos tomado medidas sobre el contenido conforme a nuestras condiciones de uso.",
            [NoticeMailKind.Dismissed] =
                "Hemos revisado tu aviso y no hemos encontrado motivos para retirar el contenido. Si no estás de acuerdo, " +
                "puedes escribirnos a la dirección de contacto que figura en el aviso legal de Peaker."
        },
        new Dictionary<ReportReason, string>
        {
            [ReportReason.Spam] = "spam",
            [ReportReason.Harassment] = "acoso",
            [ReportReason.HateSpeech] = "discurso de odio",
            [ReportReason.Violence] = "violencia",
            [ReportReason.SexualContent] = "contenido sexual",
            [ReportReason.IllegalContent] = "contenido ilegal",
            [ReportReason.IntellectualProperty] = "propiedad intelectual",
            [ReportReason.PersonalData] = "datos personales",
            [ReportReason.Other] = "otro motivo"
        },
        "Contenido: {0} · Motivo: {1} · Referencia: {2}",
        "El equipo de Peaker");

    private static readonly NoticeMailTexts English = new(
        "Hello {0},",
        new Dictionary<NoticeMailKind, string>
        {
            [NoticeMailKind.Acknowledgement] = "We have received your notice ({0})",
            [NoticeMailKind.ActionTaken] = "Decision on your notice ({0})",
            [NoticeMailKind.Dismissed] = "Decision on your notice ({0})"
        },
        new Dictionary<NoticeMailKind, string>
        {
            [NoticeMailKind.Acknowledgement] =
                "We have received your notice. We will review it within 72 hours and write back with our decision.",
            [NoticeMailKind.ActionTaken] =
                "We have reviewed your notice and taken action on the content under our terms of use.",
            [NoticeMailKind.Dismissed] =
                "We have reviewed your notice and found no grounds to remove the content. If you disagree, you can write " +
                "to the contact address listed in Peaker's legal notice."
        },
        new Dictionary<ReportReason, string>
        {
            [ReportReason.Spam] = "spam",
            [ReportReason.Harassment] = "harassment",
            [ReportReason.HateSpeech] = "hate speech",
            [ReportReason.Violence] = "violence",
            [ReportReason.SexualContent] = "sexual content",
            [ReportReason.IllegalContent] = "illegal content",
            [ReportReason.IntellectualProperty] = "intellectual property",
            [ReportReason.PersonalData] = "personal data",
            [ReportReason.Other] = "other"
        },
        "Content: {0} · Reason: {1} · Reference: {2}",
        "The Peaker team");

    public static NoticeMailTexts For(string? locale) =>
        locale is null or SpanishLocale ? Spanish : English;
}
