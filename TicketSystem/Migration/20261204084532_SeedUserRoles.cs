using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TicketSystem.Migrations
{
    /// <inheritdoc />
    public partial class SeedUserRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                INSERT INTO "UserRoles" ("RoleName", "CreatedAt", "UpdatedAt")
                SELECT roles."RoleName", NOW(), NOW()
                FROM (VALUES ('Initiator'), ('Owner'), ('Approver')) AS roles("RoleName")
                WHERE NOT EXISTS (
                    SELECT 1 FROM "UserRoles" AS existing
                    WHERE existing."RoleName" = roles."RoleName"
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Roles may have existed before this migration or be referenced by users.
        }
    }
}
