using GHCAA.Application.DTOs;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace GHCAA.Infrastructure.Services
{
    public class FinancialLedgerService : IFinancialLedgerService
    {
        private readonly ApplicationDbContext _db;

        public FinancialLedgerService(ApplicationDbContext db)
        {
            _db = db;
        }

        public async Task<object> GetRecordsAsync(int page = 1, int pageSize = 10, int? year = null, string? search = null, Enums.FinancialRecordType? type = null, bool includeDeleted = false, CancellationToken cancellationToken = default)
        {
            // 82.32: page/pageSize were never validated. page=0 or negative produced a negative
            // SQL OFFSET (provider exception); pageSize=0 divided by zero below, and casting
            // double.PositiveInfinity to int is unspecified (yields int.MinValue), so the response
            // advertised a TotalPages of roughly -2.1 billion instead of failing cleanly.
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 200) pageSize = 200;

            // includeDeleted brings back rows archived before the ledger became append-only.
            var query = includeDeleted
                ? _db.FinancialRecords.IgnoreQueryFilters().AsQueryable()
                : _db.FinancialRecords.AsQueryable();

            if (year.HasValue)
                query = query.Where(r => r.Year == year.Value);

            if (type.HasValue)
                query = query.Where(r => r.RecordType == type.Value);

            if (!string.IsNullOrEmpty(search))
            {
                var s = search.ToLower();
                query = query.Where(r =>
                    (r.Description != null && r.Description.ToLower().Contains(s)) ||
                    (r.Reference != null && r.Reference.ToLower().Contains(s)));
            }

            var totalItems = await query.CountAsync(cancellationToken);
            var items = await query.OrderByDescending(r => r.Date)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return new
            {
                TotalItems = totalItems,
                TotalPages = (int)Math.Ceiling(totalItems / (double)pageSize),
                CurrentPage = page,
                PageSize = pageSize,
                Items = items
            };
        }

        public async Task<IEnumerable<FinancialRecord>> GetAllRecordsForExportAsync(int? year = null, CancellationToken cancellationToken = default)
        {
            var query = _db.FinancialRecords.AsQueryable();
            if (year.HasValue) query = query.Where(r => r.Year == year.Value);
            return await query.OrderByDescending(r => r.Date).ToListAsync(cancellationToken);
        }

        public async Task<FinancialRecord> AddRecordAsync(FinancialRecord record, CancellationToken cancellationToken = default)
        {
            // 82.32: the client posts a FinancialRecord body directly. Without this, an admin
            // could set isArchived/deletedByAdminId/updatedAt/updatedByAdminId on creation — forging
            // an attribution the whole point of 82.16 was to make trustworthy. CreatedByAdminId is
            // not reset here: the controller sets it from the caller's claim after binding, and
            // that assignment must win over whatever the client posted, not this one.
            record.UpdatedAt = null;
            record.UpdatedByAdminId = null;
            record.IsArchived = false;
            record.DeletedAt = null;
            record.DeletedByAdminId = null;
            record.PaymentHistoryId = null;
            record.ReversesRecordId = null;

            record.Date = DateTime.SpecifyKind(record.Date, DateTimeKind.Utc);
            record.CreatedAt = DateTime.UtcNow;
            await _db.FinancialRecords.AddAsync(record, cancellationToken);
            await _db.SaveChangesAsync(cancellationToken);
            return record;
        }

        public async Task<LedgerReversalResult> ReverseRecordAsync(int id, string reason, int adminId, CancellationToken cancellationToken = default)
        {
            var original = await _db.FinancialRecords.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
            if (original == null) return new LedgerReversalResult { Outcome = LedgerReversalOutcome.NotFound };
            if (original.ReversesRecordId != null) return new LedgerReversalResult { Outcome = LedgerReversalOutcome.IsReversal };
            // Reversing only the entry would leave the payment marked as completed.
            if (original.PaymentHistoryId != null) return new LedgerReversalResult { Outcome = LedgerReversalOutcome.IsPayment };
            if (await _db.FinancialRecords.AnyAsync(r => r.ReversesRecordId == id, cancellationToken))
                return new LedgerReversalResult { Outcome = LedgerReversalOutcome.AlreadyReversed };

            var reversal = LedgerEntries.Reversal(original, reason, adminId);
            _db.FinancialRecords.Add(reversal);

            // The pledge or award goes back to unpaid, so it can be confirmed again with the right figures.
            var pledges = await _db.CampaignPledges.IgnoreQueryFilters().Where(p => p.FinancialRecordId == id).ToListAsync(cancellationToken);
            foreach (var pledge in pledges)
            {
                pledge.AmountReceived = 0;
                pledge.Status = Enums.PledgeStatus.Pledged;
                pledge.FinancialRecordId = null;
            }
            var awards = await _db.ScholarshipAwards.IgnoreQueryFilters().Where(a => a.FinancialRecordId == id).ToListAsync(cancellationToken);
            foreach (var award in awards)
            {
                award.DisbursementStatus = Enums.DisbursementStatus.Approved;
                award.FinancialRecordId = null;
            }

            try
            {
                await _db.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException)
            {
                // The unique index stops a second admin reversing the same row at the same moment.
                _db.Entry(reversal).State = EntityState.Detached;
                foreach (var pledge in pledges) _db.Entry(pledge).State = EntityState.Detached;
                foreach (var award in awards) _db.Entry(award).State = EntityState.Detached;
                if (!await _db.FinancialRecords.AnyAsync(r => r.ReversesRecordId == id, cancellationToken)) throw;
                return new LedgerReversalResult { Outcome = LedgerReversalOutcome.AlreadyReversed };
            }

            return new LedgerReversalResult { Outcome = LedgerReversalOutcome.Done, Record = reversal };
        }

        public async Task<LedgerSummaryDto> GetSummaryAsync(int year, CancellationToken cancellationToken = default)
        {
            var records = await _db.FinancialRecords
                .Where(r => r.Year == year)
                .ToListAsync(cancellationToken);

            // Payments completed before verification posted a ledger row have none, so they are
            // added here as their own line. A payment with a row is already in the records above.
            var memberPayments = await _db.PaymentHistories
                .IgnoreQueryFilters()
                .Where(p => p.Status == Enums.PaymentStatus.Completed && !p.IsArchived && p.PaidAt.Year == year
                    && !_db.FinancialRecords.Any(r => r.PaymentHistoryId == p.Id))
                .ToListAsync(cancellationToken);

            var ledgerIncome = records.Where(r => r.RecordType == Enums.FinancialRecordType.Income).Sum(r => r.Amount);
            var memberPaymentTotal = memberPayments.Sum(p => p.Amount);
            var totalIncome = ledgerIncome + memberPaymentTotal;
            var totalExpense = records.Where(r => r.RecordType == Enums.FinancialRecordType.Expense).Sum(r => r.Amount);

            var byCategory = records
                .GroupBy(r => new { r.RecordType, r.FinancialCategory })
                .Select(g => new LedgerCategorySummaryDto
                {
                    Type = g.Key.RecordType.ToString(),
                    FinancialCategory = g.Key.FinancialCategory.ToString(),
                    Total = g.Sum(r => r.Amount)
                })
                .ToList();

            if (memberPaymentTotal > 0)
            {
                var byPaymentCategory = memberPayments
                    .GroupBy(p => p.FinancialCategory)
                    .Select(g => new LedgerCategorySummaryDto
                    {
                        Type = "Income (Payment History)",
                        FinancialCategory = g.Key.ToString(),
                        Total = g.Sum(p => p.Amount)
                    });
                byCategory.AddRange(byPaymentCategory);
            }

            return new LedgerSummaryDto
            {
                Year = year,
                TotalIncome = totalIncome,
                TotalExpense = totalExpense,
                NetBalance = totalIncome - totalExpense,
                Details = byCategory
            };
        }

        public async Task<byte[]> ExportRecordsAsync(int? year = null, CancellationToken cancellationToken = default)
        {
            var records = await GetAllRecordsForExportAsync(year, cancellationToken);

            var csv = new System.Text.StringBuilder();
            csv.AppendLine("Date,Type,Category,Amount,Description,Reference");

            foreach (var r in records)
            {
                csv.AppendLine($"{r.Date:yyyy-MM-dd},{r.RecordType},{r.FinancialCategory},{r.Amount},\"{EscapeCsvFormula(r.Description)}\",\"{EscapeCsvFormula(r.Reference)}\"");
            }

            return System.Text.Encoding.UTF8.GetBytes(csv.ToString());
        }

        // 82.32: Description/Reference are admin-entered free text, quoted for embedded quotes but
        // not neutralised for a leading =, +, - or @ — a value like =HYPERLINK("http://evil/",...)
        // executes as a formula the moment this CSV is opened in Excel/Sheets. Prefixing with a
        // single quote makes the cell content literal without changing what a human reading the
        // CSV sees.
        private static string EscapeCsvFormula(string? value)
        {
            var escaped = value?.Replace("\"", "\"\"") ?? string.Empty;
            return escaped.Length > 0 && (escaped[0] == '=' || escaped[0] == '+' || escaped[0] == '-' || escaped[0] == '@')
                ? "'" + escaped
                : escaped;
        }
    }
}
