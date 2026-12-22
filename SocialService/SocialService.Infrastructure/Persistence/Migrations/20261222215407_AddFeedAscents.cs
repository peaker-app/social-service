using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SocialService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFeedAscents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "feed_ascents",
                columns: table => new
                {
                    ascent_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    peak_id = table.Column<Guid>(type: "uuid", nullable: false),
                    peak_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    peak_altitude_m = table.Column<int>(type: "integer", nullable: true),
                    ascent_date = table.Column<DateOnly>(type: "date", nullable: false),
                    visibility = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    moderation_status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "Visible"),
                    registered_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    is_deleted = table.Column<bool>(type: "boolean", nullable: false),
                    last_event_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_feed_ascents", x => x.ascent_id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_feed_ascents_peak",
                table: "feed_ascents",
                column: "peak_id");

            migrationBuilder.CreateIndex(
                name: "ix_feed_ascents_public_peak",
                table: "feed_ascents",
                columns: new[] { "user_id", "peak_id" },
                filter: "NOT is_deleted AND moderation_status = 'Visible' AND visibility = 'Public'");

            migrationBuilder.CreateIndex(
                name: "ix_feed_ascents_user_registered",
                table: "feed_ascents",
                columns: new[] { "user_id", "registered_at_utc", "ascent_id" },
                descending: new[] { false, true, true },
                filter: "NOT is_deleted AND moderation_status = 'Visible' AND visibility <> 'Private' AND registered_at_utc IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "feed_ascents");
        }
    }
}
