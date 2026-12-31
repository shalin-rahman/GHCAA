using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GHCAA.Infrastructure.Data.Migrations.PgSql
{
    /// <inheritdoc />
    public partial class UniqueElectionPurgeRecord : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DROP INDEX IF EXISTS "IX_ElectionPurgeRecords_ElectionId";""");
            migrationBuilder.Sql("""CREATE UNIQUE INDEX IF NOT EXISTS "IX_ElectionPurgeRecords_ElectionId" ON "ElectionPurgeRecords" ("ElectionId");""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DROP INDEX IF EXISTS "IX_ElectionPurgeRecords_ElectionId";""");
            migrationBuilder.Sql("""CREATE INDEX IF NOT EXISTS "IX_ElectionPurgeRecords_ElectionId" ON "ElectionPurgeRecords" ("ElectionId");""");
        }
    }
}
