namespace SocialService.Infrastructure.Suggestions;

internal static class SuggestionSql
{
    private const string EligibleCandidate = """
        c.moderation_status = 'Visible'
        AND NOT EXISTS (SELECT 1 FROM follows f WHERE f.follower_id = @me AND f.followee_id = c.user_id)
        AND NOT EXISTS (SELECT 1 FROM blocks b
            WHERE (b.blocker_id = @me AND b.blocked_id = c.user_id) OR (b.blocker_id = c.user_id AND b.blocked_id = @me))
        AND NOT EXISTS (SELECT 1 FROM suggestion_opt_outs o WHERE o.user_id = c.user_id)
        AND NOT EXISTS (SELECT 1 FROM suggestion_dismissals d WHERE d.user_id = @me AND d.dismissed_user_id = c.user_id)
        """;

    public const string Score = $"""
        WITH me AS (
            SELECT country_code FROM profile_directory WHERE user_id = @me
        ), my_peaks AS (
            SELECT peak_id FROM feed_ascents
            WHERE user_id = @me AND NOT is_deleted
            GROUP BY peak_id
            ORDER BY max(ascent_date) DESC, peak_id
            LIMIT 100
        ), by_peaks AS (
            SELECT pairs.user_id, count(*)::int AS peaks
            FROM (
                SELECT DISTINCT recent.user_id, m.peak_id
                FROM my_peaks m
                CROSS JOIN LATERAL (
                    SELECT a.user_id FROM feed_ascents a
                    WHERE a.peak_id = m.peak_id AND NOT a.is_deleted AND a.moderation_status = 'Visible' AND a.visibility = 'Public'
                    ORDER BY a.ascent_date DESC
                    LIMIT 1000
                ) recent
                WHERE recent.user_id <> @me
            ) pairs
            GROUP BY pairs.user_id
        ), by_zone AS (
            SELECT c.user_id, 0 AS peaks
            FROM profile_directory c CROSS JOIN me
            WHERE c.country_code = me.country_code AND c.user_id <> @me
                AND NOT EXISTS (SELECT 1 FROM by_peaks p WHERE p.user_id = c.user_id)
                AND {EligibleCandidate}
            ORDER BY c.user_id DESC
            LIMIT 100
        ), candidates AS (
            SELECT user_id, peaks FROM by_peaks
            UNION ALL
            SELECT user_id, peaks FROM by_zone
        )
        SELECT c.user_id AS "UserId", x.peaks AS "PeaksInCommon", coalesce(c.country_code = me.country_code, false) AS "SameZone"
        FROM candidates x
        JOIN profile_directory c ON c.user_id = x.user_id
        LEFT JOIN me ON true
        WHERE {EligibleCandidate}
        ORDER BY 3 * least(x.peaks, 10) + CASE WHEN c.country_code = me.country_code THEN 2 ELSE 0 END DESC,
            x.peaks DESC, c.user_id DESC
        LIMIT 100
        """;

    public const string Eligible = $"""
        SELECT c.user_id AS "UserId", c.visibility = 'Public' AS "IsPublic"
        FROM profile_directory c
        WHERE c.user_id = ANY(@ids) AND {EligibleCandidate}
        """;
}
