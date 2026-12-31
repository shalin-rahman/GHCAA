using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace GHCAA.Infrastructure.Data.Migrations.PgSql
{
    /// <inheritdoc />
    public partial class LedgerReversalAndAmendmentProposals : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE "FinancialRecords" ADD COLUMN IF NOT EXISTS "PaymentHistoryId" integer NULL;""");
            migrationBuilder.Sql("""ALTER TABLE "FinancialRecords" ADD COLUMN IF NOT EXISTS "ReversesRecordId" integer NULL;""");
            migrationBuilder.Sql("""CREATE UNIQUE INDEX IF NOT EXISTS "IX_FinancialRecords_PaymentHistoryId" ON "FinancialRecords" ("PaymentHistoryId");""");
            migrationBuilder.Sql("""CREATE UNIQUE INDEX IF NOT EXISTS "IX_FinancialRecords_ReversesRecordId" ON "FinancialRecords" ("ReversesRecordId");""");
            migrationBuilder.Sql("""ALTER TABLE "FinancialRecords" DROP CONSTRAINT IF EXISTS "FK_FinancialRecords_PaymentHistories_PaymentHistoryId";""");
            migrationBuilder.Sql("""ALTER TABLE "FinancialRecords" ADD CONSTRAINT "FK_FinancialRecords_PaymentHistories_PaymentHistoryId" FOREIGN KEY ("PaymentHistoryId") REFERENCES "PaymentHistories" ("Id") ON DELETE RESTRICT;""");
            migrationBuilder.Sql("""ALTER TABLE "FinancialRecords" DROP CONSTRAINT IF EXISTS "FK_FinancialRecords_FinancialRecords_ReversesRecordId";""");
            migrationBuilder.Sql("""ALTER TABLE "FinancialRecords" ADD CONSTRAINT "FK_FinancialRecords_FinancialRecords_ReversesRecordId" FOREIGN KEY ("ReversesRecordId") REFERENCES "FinancialRecords" ("Id") ON DELETE RESTRICT;""");

            migrationBuilder.Sql("""ALTER TABLE "Constitutions" ADD COLUMN IF NOT EXISTS "ProposalRoute" integer NULL;""");
            migrationBuilder.Sql("""ALTER TABLE "Constitutions" ADD COLUMN IF NOT EXISTS "CirculatedOn" timestamp with time zone NULL;""");
            migrationBuilder.Sql("""ALTER TABLE "Constitutions" ADD COLUMN IF NOT EXISTS "VotingOpensOn" timestamp with time zone NULL;""");
            migrationBuilder.Sql("""ALTER TABLE "Constitutions" ADD COLUMN IF NOT EXISTS "VotingClosesOn" timestamp with time zone NULL;""");
            migrationBuilder.Sql("""ALTER TABLE "AmendmentVotes" ADD COLUMN IF NOT EXISTS "EligibilityBasis" character varying(200) NULL;""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""ALTER TABLE "AmendmentVotes" DROP COLUMN IF EXISTS "EligibilityBasis";""");
            migrationBuilder.Sql("""ALTER TABLE "Constitutions" DROP COLUMN IF EXISTS "VotingClosesOn";""");
            migrationBuilder.Sql("""ALTER TABLE "Constitutions" DROP COLUMN IF EXISTS "VotingOpensOn";""");
            migrationBuilder.Sql("""ALTER TABLE "Constitutions" DROP COLUMN IF EXISTS "CirculatedOn";""");
            migrationBuilder.Sql("""ALTER TABLE "Constitutions" DROP COLUMN IF EXISTS "ProposalRoute";""");
            migrationBuilder.Sql("""ALTER TABLE "FinancialRecords" DROP COLUMN IF EXISTS "ReversesRecordId";""");
            migrationBuilder.Sql("""ALTER TABLE "FinancialRecords" DROP COLUMN IF EXISTS "PaymentHistoryId";""");
        }
    }
}
