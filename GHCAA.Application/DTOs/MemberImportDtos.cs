using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;

namespace GHCAA.Application.DTOs
{
    public class MemberImportRequestDto
    {
        public IFormFile ExcelFile { get; set; } = null!;
        public List<IFormFile> Photos { get; set; } = new();

        // JSON string mapping: { "ExcelColumnName": "SystemPropertyName" }
        public string ColumnMappingJson { get; set; } = "{}";

        // JSON string naming: { "SystemPropertyName": "DefaultValue" }
        public string DefaultValuesJson { get; set; } = "{}";
    }

    public class MemberImportResultDto
    {
        public int SuccessCount { get; set; }
        public int FailureCount { get; set; }
        public List<string> Errors { get; set; } = new();

        // Spec 008 FR-5: what the run did to each table. All zero when a write failed and nothing was saved.
        public List<MemberImportTableCountDto> Tables { get; set; } = new();

        // Anything here means the file was refused and nothing was written. The controller answers 400 with it.
        [JsonIgnore]
        public List<MemberImportCellErrorDto> CellErrors { get; set; } = new();
    }

    public class MemberImportPreviewDto
    {
        public List<MemberImportColumnDto> Columns { get; set; } = new();
        public List<MemberImportPreviewRowDto> Rows { get; set; } = new();
        public List<MemberImportCellErrorDto> Errors { get; set; } = new();
        public bool CanCommit => Errors.Count == 0;
    }

    public class MemberImportColumnDto
    {
        // The key used in ColumnMappingJson.
        public string Key { get; set; } = string.Empty;
        public string Header { get; set; } = string.Empty;
    }

    public class MemberImportPreviewRowDto
    {
        // Counts from 1 on the first data row, so the header is not counted.
        public int RowIndex { get; set; }

        // Same order as Columns.
        public List<string> Cells { get; set; } = new();
    }

    public class MemberImportCellErrorDto
    {
        // 0 means the error is about the whole file.
        public int RowIndex { get; set; }

        // Empty when no single column is at fault.
        public string ColumnKey { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
    }

    public class MemberImportTableCountDto
    {
        public string Table { get; set; } = string.Empty;
        public int Inserted { get; set; }
        public int Updated { get; set; }
        public int Skipped { get; set; }
    }
}
