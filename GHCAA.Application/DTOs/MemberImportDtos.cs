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
    }

    public class MemberImportTableCountDto
    {
        public string Table { get; set; } = string.Empty;
        public int Inserted { get; set; }
        public int Updated { get; set; }
        public int Skipped { get; set; }
    }
}
