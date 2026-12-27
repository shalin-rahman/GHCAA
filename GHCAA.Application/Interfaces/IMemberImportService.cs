using GHCAA.Application.DTOs;

namespace GHCAA.Application.Interfaces
{
    public interface IMemberImportService
    {
        Task<MemberImportResultDto> ImportMembersAsync(MemberImportRequestDto request, CancellationToken cancellationToken = default);
        // Runs every check the import runs and writes nothing.
        Task<MemberImportPreviewDto> PreviewAsync(MemberImportRequestDto request, CancellationToken cancellationToken = default);
        Task<byte[]> ExportMembersToExcelAsync(CancellationToken cancellationToken = default);
    }
}
