using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SocialService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFollowsAndProfileDirectory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "follows",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    follower_id = table.Column<Guid>(type: "uuid", nullable: false),
                    followee_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    requested_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    accepted_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_follows", x => x.id);
                    table.CheckConstraint("ck_follows_not_self", "follower_id <> followee_id");
                });

            migrationBuilder.CreateTable(
                name: "profile_directory",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    visibility = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    last_event_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_profile_directory", x => x.user_id);
                });

            migrationBuilder.CreateIndex(
                name: "ix_follows_followee_accepted",
                table: "follows",
                columns: new[] { "followee_id", "accepted_at_utc" },
                descending: new[] { false, true },
                filter: "status = 'Accepted'");

            migrationBuilder.CreateIndex(
                name: "ix_follows_followee_pending",
                table: "follows",
                columns: new[] { "followee_id", "requested_at_utc" },
                descending: new[] { false, true },
                filter: "status = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "ix_follows_follower_accepted",
                table: "follows",
                columns: new[] { "follower_id", "accepted_at_utc" },
                descending: new[] { false, true },
                filter: "status = 'Accepted'");

            migrationBuilder.CreateIndex(
                name: "ix_follows_follower_pending",
                table: "follows",
                column: "follower_id",
                filter: "status = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "ux_follows_pair",
                table: "follows",
                columns: new[] { "follower_id", "followee_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "follows");

            migrationBuilder.DropTable(
                name: "profile_directory");
        }
    }
}
