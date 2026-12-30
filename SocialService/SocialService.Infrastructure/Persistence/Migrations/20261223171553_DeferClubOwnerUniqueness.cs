using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SocialService.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DeferClubOwnerUniqueness : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_club_memberships_owner",
                table: "club_memberships");

            migrationBuilder.Sql(
                """
                ALTER TABLE club_memberships
                ADD CONSTRAINT ux_club_memberships_owner
                EXCLUDE USING btree (club_id WITH =) WHERE (role = 'Owner')
                DEFERRABLE INITIALLY DEFERRED;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE club_memberships DROP CONSTRAINT IF EXISTS ux_club_memberships_owner;");

            migrationBuilder.CreateIndex(
                name: "ux_club_memberships_owner",
                table: "club_memberships",
                column: "club_id",
                unique: true,
                filter: "role = 'Owner'");
        }
    }
}
