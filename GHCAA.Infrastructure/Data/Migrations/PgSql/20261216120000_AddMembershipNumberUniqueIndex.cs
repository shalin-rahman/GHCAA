using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GHCAA.Infrastructure.Data.Migrations.PgSql
{
    /// <inheritdoc />
    public partial class AddMembershipNumberUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 88.1. A blank number is no number, and would collide under the unique index.
            migrationBuilder.Sql("""UPDATE "Members" SET "MembershipNumber" = NULL WHERE "MembershipNumber" IS NOT NULL AND btrim("MembershipNumber") = '';""");

            // Owner rule (2026-12-15): a duplicated number stays on the non-archived row, else on the
            // highest Id, and the other rows lose it. Rollback cannot give those numbers back.
            migrationBuilder.Sql("""
                WITH ranked AS (
                    SELECT "Id", ROW_NUMBER() OVER (
                        PARTITION BY "MembershipNumber" ORDER BY "IsArchived" ASC, "Id" DESC) AS rn
                    FROM "Members"
                    WHERE "MembershipNumber" IS NOT NULL
                )
                UPDATE "Members" m SET "MembershipNumber" = NULL
                FROM ranked r
                WHERE m."Id" = r."Id" AND r.rn > 1;
                """);

            migrationBuilder.Sql("""CREATE UNIQUE INDEX IF NOT EXISTS "IX_Members_MembershipNumber" ON "Members" ("MembershipNumber") WHERE "MembershipNumber" IS NOT NULL;""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DROP INDEX IF EXISTS "IX_Members_MembershipNumber";""");
        }
    }
}
