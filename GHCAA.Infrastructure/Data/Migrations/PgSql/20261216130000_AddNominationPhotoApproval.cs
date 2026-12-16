using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GHCAA.Infrastructure.Data.Migrations.PgSql
{
    /// <inheritdoc />
    public partial class AddNominationPhotoApproval : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE "Nominations" ADD COLUMN IF NOT EXISTS "PhotoStatus" integer NOT NULL DEFAULT 0;""");
            migrationBuilder.Sql("""ALTER TABLE "Nominations" ADD COLUMN IF NOT EXISTS "PhotoApprovedByUserId" integer NULL;""");
            migrationBuilder.Sql("""ALTER TABLE "Nominations" ADD COLUMN IF NOT EXISTS "PhotoApprovedAt" timestamp with time zone NULL;""");

            // 37.16h, owner answer 2026-12-15: photos already on a declared or archived election
            // (phase 8 or 9) count as approved so published history does not change. The rest wait
            // for an official. Only rows still at None (0) are touched, so a rerun changes nothing.
            migrationBuilder.Sql("""
                UPDATE "Nominations" n
                SET "PhotoStatus" = CASE WHEN e."Phase" >= 8 THEN 2 ELSE 1 END
                FROM "Elections" e
                WHERE n."ElectionId" = e."Id"
                  AND n."PhotoStatus" = 0
                  AND n."PhotoPath" IS NOT NULL AND btrim(n."PhotoPath") <> '';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE "Nominations" DROP COLUMN IF EXISTS "PhotoApprovedAt";""");
            migrationBuilder.Sql("""ALTER TABLE "Nominations" DROP COLUMN IF EXISTS "PhotoApprovedByUserId";""");
            migrationBuilder.Sql("""ALTER TABLE "Nominations" DROP COLUMN IF EXISTS "PhotoStatus";""");
        }
    }
}
