using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GHCAA.Infrastructure.Data.Migrations.PgSql
{
    /// <inheritdoc />
    public partial class AddReminderSentMarks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 84.81. ReminderSweep sets these once a reminder goes out. IF NOT EXISTS because a
            // database built by EnsureCreated already has the columns.
            migrationBuilder.Sql("""ALTER TABLE "MembershipDues" ADD COLUMN IF NOT EXISTS "ReminderSentAt" timestamp with time zone;""");
            migrationBuilder.Sql("""ALTER TABLE "EventRegistrations" ADD COLUMN IF NOT EXISTS "ReminderSentAt" timestamp with time zone;""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE "EventRegistrations" DROP COLUMN IF EXISTS "ReminderSentAt";""");
            migrationBuilder.Sql("""ALTER TABLE "MembershipDues" DROP COLUMN IF EXISTS "ReminderSentAt";""");
        }
    }
}
