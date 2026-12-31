using GHCAA.Application.DTOs;
using GHCAA.Domain;
using GHCAA.Domain.Models;

namespace GHCAA.Application.Interfaces
{
    public interface IFinancialLedgerService
    {
        // includeDeleted, off by default, also returns rows archived before the ledger became append-only.
        Task<object> GetRecordsAsync(int page = 1, int pageSize = 10, int? year = null, string? search = null, Enums.FinancialRecordType? type = null, bool includeDeleted = false, CancellationToken cancellationToken = default);
        Task<IEnumerable<FinancialRecord>> GetAllRecordsForExportAsync(int? year = null, CancellationToken cancellationToken = default);
        Task<FinancialRecord> AddRecordAsync(FinancialRecord record, CancellationToken cancellationToken = default);
        // A ledger row is corrected only by a second row with the opposite amount.
        Task<LedgerReversalResult> ReverseRecordAsync(int id, string reason, int adminId, CancellationToken cancellationToken = default);

        Task<LedgerSummaryDto> GetSummaryAsync(int year, CancellationToken cancellationToken = default);
        Task<byte[]> ExportRecordsAsync(int? year = null, CancellationToken cancellationToken = default);
    }
}
