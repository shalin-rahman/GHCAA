namespace GHCAA.Application.DTOs
{
    public class BulkEmailDto
    {
        public string TemplateCode { get; set; } = null!;
        public Dictionary<string, string>? CustomVars { get; set; }

        // Target filters
        public int? PassingYear { get; set; }
        public List<int>? PassingYears { get; set; } // Support multiple
        public string? MembershipType { get; set; }
        public List<string>? MembershipTypes { get; set; } // Support multiple
        public int? MemberId { get; set; }
    }

    public class CustomEmailDto
    {
        public List<string> Emails { get; set; } = new();
        public string? TemplateCode { get; set; }
        public string? Subject { get; set; }
        public string? Body { get; set; }

        // Optional filters for manual message
        public string? TargetMethod { get; set; }
        public string? TargetValue { get; set; }
        public List<string>? TargetValues { get; set; } // Support multiple
        public string Channel { get; set; } = "email"; // "email", "push", "sms", "both"
    }

    // 100.4. Counts shown before a batch send is confirmed.
    public class BatchPreviewDto
    {
        public int Recipients { get; set; }
        public int OptedOut { get; set; }
    }

    public class BatchQueuedDto
    {
        public int BatchId { get; set; }
        public int Recipients { get; set; }
        public int Skipped { get; set; }
    }

    public class BatchStatusDto
    {
        public int Id { get; set; }
        public string Status { get; set; } = string.Empty;
        public int Recipients { get; set; }
        public int Pending { get; set; }
        public int Sent { get; set; }
        public int Failed { get; set; }
        // Members who opted out when the batch was queued, plus those who opted out or were archived before their row was sent.
        public int Skipped { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
    }
}
