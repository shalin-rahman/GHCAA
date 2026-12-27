using GHCAA.API.Extensions;
using GHCAA.Application.DTOs;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GHCAA.API.Controllers
{
    [ApiController]
    [Route("api/admin/members/import")]
    [Authorize(Policy = Constants.Policies.AdminOnly)]
    public class MemberImportController : ControllerBase
    {
        private readonly IMemberImportService _importService;
        private readonly IFileValidationService _fileValidationService;

        public MemberImportController(IMemberImportService importService, IFileValidationService fileValidationService)
        {
            _importService = importService;
            _fileValidationService = fileValidationService;
        }

        [HttpPost("preview")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Preview([FromForm] MemberImportRequestDto request, CancellationToken cancellationToken)
        {
            var refusal = await ValidateUploadAsync(request, cancellationToken);
            return refusal ?? Ok(await _importService.PreviewAsync(request, cancellationToken));
        }

        [HttpPost]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Import([FromForm] MemberImportRequestDto request, CancellationToken cancellationToken)
        {
            var refusal = await ValidateUploadAsync(request, cancellationToken);
            if (refusal != null) return refusal;

            var result = await _importService.ImportMembersAsync(request, cancellationToken);
            return result.CellErrors.Count > 0 ? BadRequest(new { errors = result.CellErrors }) : Ok(result);
        }

        private async Task<IActionResult?> ValidateUploadAsync(MemberImportRequestDto request, CancellationToken cancellationToken)
        {
            if (request.ExcelFile == null || request.ExcelFile.Length == 0)
                return Problem(detail: "No file uploaded. Upload a .xlsx or .csv file.", statusCode: StatusCodes.Status400BadRequest);

            var extension = Path.GetExtension(request.ExcelFile.FileName);
            if (extension.Equals(Constants.MemberImport.CsvExtension, StringComparison.OrdinalIgnoreCase))
            {
                var csvError = await ValidateCsvAsync(request.ExcelFile!, cancellationToken);
                if (csvError != null) return Problem(detail: csvError, statusCode: StatusCodes.Status400BadRequest);
            }
            else if (extension.Equals(Constants.MemberImport.XlsxExtension, StringComparison.OrdinalIgnoreCase))
            {
                var excelValidation = _fileValidationService.ValidateFormFile(request.ExcelFile, FileCategory.Spreadsheet, Constants.MemberImport.MaxFileBytes);
                if (!excelValidation.IsValid) return Problem(detail: excelValidation.ErrorMessage, statusCode: StatusCodes.Status400BadRequest);
            }
            else
            {
                return Problem(detail: "Unsupported file extension. Upload a .xlsx or .csv file.", statusCode: StatusCodes.Status400BadRequest);
            }

            foreach (var photo in request.Photos)
            {
                var photoValidation = _fileValidationService.ValidateFormFile(photo, FileCategory.Image, 5 * 1024 * 1024);
                if (!photoValidation.IsValid) return Problem(detail: photoValidation.ErrorMessage, statusCode: StatusCodes.Status400BadRequest);
            }

            return null;
        }

        // CSV has no magic bytes to check, so a NUL byte is the sign of a binary file renamed to .csv.
        private static async Task<string?> ValidateCsvAsync(IFormFile file, CancellationToken cancellationToken)
        {
            if (file.Length == 0) return "The file is empty.";
            if (file.Length > Constants.MemberImport.MaxFileBytes) return "The file is larger than 10 MB.";

            await using var stream = file.OpenReadStream();
            var buffer = new byte[81920];
            int read;
            while ((read = await stream.ReadAsync(buffer, cancellationToken)) > 0)
            {
                if (Array.IndexOf(buffer, (byte)0, 0, read) >= 0) return "The file is not a text CSV file.";
            }
            return null;
        }

        [HttpGet("export")]
        public async Task<IActionResult> Export(CancellationToken cancellationToken)
        {
            var bytes = await _importService.ExportMembersToExcelAsync(cancellationToken);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Members_Registry_{DateTime.Now:yyyyMMdd}.xlsx");
        }
    }
}
