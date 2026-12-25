using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SocialService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFeedAscentCompanions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "feed_ascent_companions",
                columns: table => new
                {
                    ascent_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_feed_ascent_companions", x => new { x.ascent_id, x.user_id });
                    table.ForeignKey(
                        name: "FK_feed_ascent_companions_feed_ascents_ascent_id",
                        column: x => x.ascent_id,
                        principalTable: "feed_ascents",
                        principalColumn: "ascent_id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_feed_ascent_companions_user",
                table: "feed_ascent_companions",
                columns: new[] { "user_id", "ascent_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "feed_ascent_companions");
        }
    }
}
