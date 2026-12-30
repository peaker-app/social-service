using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SocialService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFollowSuggestions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "country_code",
                table: "profile_directory",
                type: "character(2)",
                fixedLength: true,
                maxLength: 2,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "suggestion_dismissals",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dismissed_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    dismissed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_suggestion_dismissals", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "suggestion_opt_outs",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    opted_out_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_suggestion_opt_outs", x => x.user_id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_profile_directory_country",
                table: "profile_directory",
                column: "country_code",
                filter: "country_code IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_feed_ascents_peak_public_date",
                table: "feed_ascents",
                columns: new[] { "peak_id", "ascent_date" },
                descending: new[] { false, true },
                filter: "NOT is_deleted AND moderation_status = 'Visible' AND visibility = 'Public'")
                .Annotation("Npgsql:IndexInclude", new[] { "user_id" });

            migrationBuilder.CreateIndex(
                name: "ix_feed_ascents_user_date",
                table: "feed_ascents",
                columns: new[] { "user_id", "ascent_date" },
                descending: new[] { false, true },
                filter: "NOT is_deleted")
                .Annotation("Npgsql:IndexInclude", new[] { "peak_id" });

            migrationBuilder.CreateIndex(
                name: "ix_suggestion_dismissals_dismissed",
                table: "suggestion_dismissals",
                column: "dismissed_user_id");

            migrationBuilder.CreateIndex(
                name: "ux_suggestion_dismissals_pair",
                table: "suggestion_dismissals",
                columns: new[] { "user_id", "dismissed_user_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "suggestion_dismissals");

            migrationBuilder.DropTable(
                name: "suggestion_opt_outs");

            migrationBuilder.DropIndex(
                name: "ix_profile_directory_country",
                table: "profile_directory");

            migrationBuilder.DropIndex(
                name: "ix_feed_ascents_peak_public_date",
                table: "feed_ascents");

            migrationBuilder.DropIndex(
                name: "ix_feed_ascents_user_date",
                table: "feed_ascents");

            migrationBuilder.DropColumn(
                name: "country_code",
                table: "profile_directory");
        }
    }
}
