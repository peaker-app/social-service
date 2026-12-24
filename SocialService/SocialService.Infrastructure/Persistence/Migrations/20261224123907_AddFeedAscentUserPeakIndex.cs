using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SocialService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFeedAscentUserPeakIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_feed_ascents_user_peak",
                table: "feed_ascents",
                columns: new[] { "user_id", "peak_id" },
                filter: "NOT is_deleted AND moderation_status = 'Visible' AND visibility <> 'Private'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_feed_ascents_user_peak",
                table: "feed_ascents");
        }
    }
}
