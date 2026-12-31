using ClosedXML.Excel;
using GHCAA.Application.DTOs;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace GHCAA.Infrastructure.Services
{
    public class MemberImportService : IMemberImportService
    {
        private readonly ApplicationDbContext _db;
        private readonly IFileStorageService _storage;
        private readonly IUserService _userService;
        private readonly ILogger<MemberImportService> _logger;
        private readonly IOrgConfigService _orgConfigService;

        public MemberImportService(
            ApplicationDbContext db,
            IFileStorageService storage,
            IUserService userService,
            ILogger<MemberImportService> logger,
            IOrgConfigService orgConfigService)
        {
            _db = db;
            _storage = storage;
            _userService = userService;
            _logger = logger;
            _orgConfigService = orgConfigService;
        }

        public async Task<byte[]> ExportMembersToExcelAsync(CancellationToken cancellationToken = default)
        {
            var members = await _db.Members
                .Include(m => m.AcademicHistory)
                .Include(m => m.ProfessionalHistory)
                .OrderBy(m => m.FullName)
                .ToListAsync(cancellationToken);

            using var workbook = new XLWorkbook();
            var worksheet = workbook.Worksheets.Add("Members Registry");

            // --- Headers (Personal) ---
            string[] headers = {
                "ID", "FullName", "FatherName", "MotherName", "DateOfBirth", "Gender", "BloodGroup",
                "NID", "MobileNo", "Email", "PresentAddress", "PermanentAddress", "TShirtSize",
                "HSCAdmissionYear", "HighestCertificate", "HighestCertificateGroup", "HighestCertificateSubject", "HighestCertificatePassingYear",
                "GHCAdmissionYear", "GHCLastCertificate", "GHCLastCertificateGroup", "GHCLastCertificateSubject", "GHCLastCertificatePassingYear",
                "ProfessionalSector", "Designation",
                "MembershipNumber", "Status", "MembershipType", "Category", "AppliedDate"
            };

            for (int i = 0; i < headers.Length; i++)
            {
                worksheet.Cell(1, i + 1).Value = headers[i];
                var cell = worksheet.Cell(1, i + 1);
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.GhostWhite;
            }

            // --- Data ---
            for (int i = 0; i < members.Count; i++)
            {
                var m = members[i];
                var row = i + 2;

                // Academics
                var ghc = m.AcademicHistory.FirstOrDefault(a => a.IsOrgProfile);
                var hsc = m.AcademicHistory.FirstOrDefault(a => a.Degree == "HSC");
                var highest = m.AcademicHistory.FirstOrDefault(a => !a.IsOrgProfile && a.Degree != "HSC")
                            ?? m.AcademicHistory.OrderByDescending(x => x.PassingYear).FirstOrDefault();

                // Professional
                var prof = m.ProfessionalHistory.FirstOrDefault(p => p.IsCurrent)
                        ?? m.ProfessionalHistory.OrderByDescending(p => p.StartDate).FirstOrDefault();

                worksheet.Cell(row, 1).Value = m.Id;
                worksheet.Cell(row, 2).Value = m.FullName;
                worksheet.Cell(row, 3).Value = m.FatherName;
                worksheet.Cell(row, 4).Value = m.MotherName;
                worksheet.Cell(row, 5).Value = m.DateOfBirth.ToString("yyyy-MM-dd");
                worksheet.Cell(row, 6).Value = m.Gender.ToString();
                worksheet.Cell(row, 7).Value = m.BloodGroup.ToString();
                worksheet.Cell(row, 8).Value = m.NID;
                worksheet.Cell(row, 9).Value = m.MobileNo;
                worksheet.Cell(row, 10).Value = m.Email;
                worksheet.Cell(row, 11).Value = m.PresentAddress;
                worksheet.Cell(row, 12).Value = m.PermanentAddress;
                worksheet.Cell(row, 13).Value = m.TShirtSize;

                // Academic - HSC/Highest
                worksheet.Cell(row, 14).Value = hsc?.AdmissionYear > 0 ? hsc.AdmissionYear.ToString() : "";
                worksheet.Cell(row, 15).Value = highest?.Degree;
                worksheet.Cell(row, 16).Value = highest?.Subject;
                worksheet.Cell(row, 17).Value = highest?.Subject; // mapped both for backward compatibility
                worksheet.Cell(row, 18).Value = highest?.PassingYear > 0 ? highest.PassingYear.ToString() : "";

                // Academic - GHC
                worksheet.Cell(row, 19).Value = ghc?.AdmissionYear > 0 ? ghc.AdmissionYear.ToString() : "";
                worksheet.Cell(row, 20).Value = ghc?.Degree;
                worksheet.Cell(row, 21).Value = ghc?.Subject;
                worksheet.Cell(row, 22).Value = ghc?.Subject;
                worksheet.Cell(row, 23).Value = ghc?.PassingYear > 0 ? ghc.PassingYear.ToString() : "";

                // Professional
                worksheet.Cell(row, 24).Value = prof?.Sector;
                worksheet.Cell(row, 25).Value = prof?.Designation;

                worksheet.Cell(row, 26).Value = m.MembershipNumber;
                worksheet.Cell(row, 27).Value = m.Status.ToString();
                worksheet.Cell(row, 28).Value = m.MembershipType.ToString();
                worksheet.Cell(row, 29).Value = m.Category.ToString();
                worksheet.Cell(row, 30).Value = m.AppliedDate.ToString("yyyy-MM-dd");
            }

            worksheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);
            return stream.ToArray();
        }

        public async Task<MemberImportPreviewDto> PreviewAsync(MemberImportRequestDto request, CancellationToken cancellationToken = default)
        {
            var check = await CheckImportAsync(request, cancellationToken);

            // The checks edit matched members in memory. Dropping them means nothing can be saved later.
            _db.ChangeTracker.Clear();

            return new MemberImportPreviewDto { Columns = check.Columns, Rows = check.Rows, Errors = check.Result.CellErrors };
        }

        public async Task<MemberImportResultDto> ImportMembersAsync(MemberImportRequestDto request, CancellationToken cancellationToken = default)
        {
            var check = await CheckImportAsync(request, cancellationToken);
            var result = check.Result;
            var batchMembers = check.Members;
            var counts = new ImportCounts();

            // A file with any error is refused as a whole, so nothing from it is saved.
            if (result.CellErrors.Count > 0)
            {
                _db.ChangeTracker.Clear();
                counts.Members.Skipped = result.FailureCount;
                result.Tables = counts.ToDtos();
                return result;
            }

            result.Tables = counts.ToDtos();
            if (!batchMembers.Any()) return result;

            var memberRole = await _db.Roles.FirstOrDefaultAsync(r => r.Name == Constants.Roles.Member, cancellationToken);
            if (memberRole == null)
                return StopBeforeSaving(result, batchMembers.Count, "The Member role is missing, so nothing was imported.");

            // Spec 008 FR-4: every write of the run is one transaction. A failed write rolls all of it back.
            // CreateUserAccountAsync saves on this same context, so its writes join the transaction.
            int? currentRow = null;
            await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);
            try
            {
                foreach (var item in batchMembers)
                {
                    if (item.IsUpdate) counts.Members.Updated++;
                    else
                    {
                        _db.Members.Add(item.Member);
                        counts.Members.Inserted++;
                    }
                }

                // Entry states tell new, changed and untouched records apart, but only until the save below.
                _db.ChangeTracker.DetectChanges();
                foreach (var item in batchMembers)
                {
                    foreach (var record in item.Member.AcademicHistory)
                        counts.AcademicRecords.Count(_db.Entry(record).State);
                    foreach (var record in item.Member.ProfessionalHistory)
                        counts.ProfessionalRecords.Count(_db.Entry(record).State);

                    if (!item.IsUpdate) continue;
                    var previousStatus = _db.Entry(item.Member).Property(m => m.Status).OriginalValue;
                    if (previousStatus != item.Member.Status)
                        _db.MembershipHistories.Add(MembershipChange.OfStatus(item.Member.Id, previousStatus, item.Member.Status, null, "Member import"));
                }

                await _db.SaveChangesAsync(cancellationToken);

                // EF Core DbContext is not thread-safe, so members are handled one at a time.
                var batchTransactionIds = new HashSet<string>(StringComparer.Ordinal);

                foreach (var item in batchMembers)
                {
                    currentRow = item.RowNum;

                    // Create or Update User Account using NID as both Username and default Password
                    var username = item.Member.NID;
                    var defaultPassword = item.Member.NID;

                    var existingUser = await _db.Users
                        .Include(u => u.Roles)
                        .FirstOrDefaultAsync(u => u.MemberId == item.Member.Id, cancellationToken);

                    if (existingUser == null)
                    {
                        await _userService.CreateUserAccountAsync(
                            item.Member.Id,
                            username,
                            defaultPassword,
                            cancellationToken);
                        counts.Users.Inserted++;

                        existingUser = await _db.Users
                            .Include(u => u.Roles)
                            .FirstOrDefaultAsync(u => u.MemberId == item.Member.Id, cancellationToken);
                    }
                    else
                    {
                        existingUser.Username = username;
                        existingUser.PasswordHash = BCrypt.Net.BCrypt.HashPassword(defaultPassword);
                        _db.Users.Update(existingUser);
                        counts.Users.Updated++;
                    }

                    if (existingUser != null)
                    {
                        if (existingUser.Roles.Any(r => r.Name == Constants.Roles.Member))
                            counts.UserRoles.Skipped++;
                        else
                        {
                            existingUser.Roles.Add(memberRole);
                            counts.UserRoles.Inserted++;
                        }
                    }

                    if (item.Payment != null)
                    {
                        var outcome = await AddImportedPaymentAsync(item.Member, item.Payment, item.RowNum, batchTransactionIds, result, cancellationToken);
                        if (outcome == PaymentOutcome.Added) counts.PaymentHistories.Inserted++;
                        else counts.PaymentHistories.Skipped++;
                    }

                    // Saved per row so a failed write names the row that caused it.
                    await _db.SaveChangesAsync(cancellationToken);
                    result.SuccessCount++;
                }

                currentRow = null;
                await transaction.CommitAsync(cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Member import rolled back at row {RowNum}", currentRow);
                try { await transaction.RollbackAsync(CancellationToken.None); }
                catch (Exception rollbackEx) { _logger.LogWarning(rollbackEx, "Rollback of a failed member import threw; disposal ends the transaction"); }
                _db.ChangeTracker.Clear();

                result.FailureCount += batchMembers.Count;
                result.SuccessCount = 0;
                var skipped = counts.Members.Skipped;
                counts = new ImportCounts();
                counts.Members.Skipped = skipped;
                var where = currentRow == null ? "Saving the batch" : $"Row {currentRow}";
                result.Errors.Add($"{where}: a record could not be written, so the import stopped. Nothing was saved. Check for duplicate transaction IDs or usernames and run the import again.");
                result.Tables = counts.ToDtos();
                return result;
            }

            result.Tables = counts.ToDtos();
            await SavePhotosAsync(request.Photos, batchMembers.Select(b => (b.Member, b.ExternalId)), result, cancellationToken);
            return result;
        }

        // Everything the import decides before its first write. Preview and commit both go through here.
        private async Task<ImportCheck> CheckImportAsync(MemberImportRequestDto request, CancellationToken cancellationToken)
        {
            var check = new ImportCheck();
            var result = check.Result;
            Dictionary<string, string> mapping;
            Dictionary<string, string> defaultValues;
            var orgConfig = await _orgConfigService.GetConfigAsync();

            try
            {
                mapping = JsonSerializer.Deserialize<Dictionary<string, string>>(request.ColumnMappingJson) ?? new();
                defaultValues = JsonSerializer.Deserialize<Dictionary<string, string>>(request.DefaultValuesJson) ?? new();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to deserialize mapping or default values");
                return RefuseFile(check, "System Error: Invalid mapping configuration.");
            }

            XLWorkbook workbook;
            try
            {
                workbook = OpenWorkbook(request.ExcelFile);
            }
            catch (Exception ex)
            {
                // ClosedXML throws on files it cannot read, and on a CSV past 16384 columns or 32767 characters in a cell.
                _logger.LogWarning(ex, "Failed to open the import file");
                return RefuseFile(check, "The file could not be read. Check that it is a valid .xlsx file or a UTF-8 .csv file.");
            }
            using var _ = workbook;
            var worksheet = workbook.Worksheets.FirstOrDefault();
            if (worksheet == null)
            {
                return RefuseFile(check, "The Excel file has no worksheets.");
            }

            var rowsUsed = worksheet.RangeUsed()?.RowsUsed();
            if (rowsUsed == null || rowsUsed.Count() <= 1)
            {
                return RefuseFile(check, "The Excel file is empty or only contains headers.");
            }

            var rows = rowsUsed.Skip(1); // Skip header

            // Duplicate header names: keep the first occurrence, ignore the rest
            var headers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var headerRow = worksheet.Row(1);
            foreach (var cell in headerRow.CellsUsed())
            {
                var headerName = cell.Value.ToString().Trim();
                if (!string.IsNullOrEmpty(headerName) && !headers.ContainsKey(headerName))
                {
                    headers.Add(headerName, cell.Address.ColumnNumber);
                }
            }

            var fileColumns = headers.OrderBy(h => h.Value).ToList();
            check.Columns = fileColumns.Select(h => new MemberImportColumnDto
            {
                Key = mapping.Keys.FirstOrDefault(k => k.Equals(h.Key, StringComparison.OrdinalIgnoreCase)) ?? h.Key,
                Header = h.Key,
            }).ToList();
            check.Rows = rows.Select(r => new MemberImportPreviewRowDto
            {
                RowIndex = r.RowNumber() - 1,
                Cells = fileColumns.Select(h => PaymentCellText(r.Cell(h.Value))).ToList(),
            }).ToList();

            // The column a cell error points at. Empty when the property is not mapped to a column in this file.
            string KeyFor(string property) =>
                mapping.FirstOrDefault(m => m.Value.Equals(property, StringComparison.OrdinalIgnoreCase) && headers.ContainsKey(m.Key)).Key ?? string.Empty;

            // Extract all search keys from Excel first to avoid full table scan
            var nidsInFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var emailsInFile = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var columnNid = mapping.FirstOrDefault(m => m.Value == nameof(Member.NID)).Key;
            var columnEmail = mapping.FirstOrDefault(m => m.Value == nameof(Member.Email)).Key;
            var columnNumber = mapping.FirstOrDefault(m => m.Value == nameof(Member.MembershipNumber)).Key;
            var numberPrefix = orgConfig.Branding.MembershipNumberPrefix;
            var candidateNumbers = new HashSet<string>(StringComparer.Ordinal);
            if (defaultValues.TryGetValue(nameof(Member.MembershipNumber), out var defaultNumber) && !string.IsNullOrWhiteSpace(defaultNumber))
                candidateNumbers.Add(defaultNumber.Trim());

            foreach (var row in rows)
            {
                if (!string.IsNullOrEmpty(columnNid) && headers.TryGetValue(columnNid, out var colNid))
                {
                    var nid = row.Cell(colNid).Value.ToString().Trim();
                    nidsInFile.Add(nid);
                    if (nid.Length > 0) candidateNumbers.Add($"{numberPrefix}{nid}");
                }
                if (!string.IsNullOrEmpty(columnEmail) && headers.TryGetValue(columnEmail, out var colEmail))
                    emailsInFile.Add(row.Cell(colEmail).Value.ToString().Trim());
                if (!string.IsNullOrEmpty(columnNumber) && headers.TryGetValue(columnNumber, out var colNumber))
                {
                    var number = row.Cell(colNumber).Value.ToString().Trim();
                    if (number.Length > 0) candidateNumbers.Add(number);
                }
            }

            // Archived members still hold their numbers under the unique index, so the query filter is off.
            var numberOwners = (await _db.Members.IgnoreQueryFilters()
                    .Where(m => m.MembershipNumber != null && candidateNumbers.Contains(m.MembershipNumber))
                    .Select(m => new { m.Id, m.MembershipNumber })
                    .ToListAsync(cancellationToken))
                .GroupBy(m => m.MembershipNumber!, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.Select(m => m.Id).ToHashSet(), StringComparer.Ordinal);
            var batchNumbers = new HashSet<string>(StringComparer.Ordinal);

            // Pre-fetch ONLY relevant members for lookup
            var existingMembers = await _db.Members
                .Include(m => m.AcademicHistory)
                .Include(m => m.ProfessionalHistory)
                .Where(m => nidsInFile.Contains(m.NID) || emailsInFile.Contains(m.Email))
                .ToListAsync(cancellationToken);

            var existingMembersByNID = existingMembers.Where(m => !string.IsNullOrEmpty(m.NID)).ToDictionary(m => m.NID, m => m, StringComparer.OrdinalIgnoreCase);
            var existingEmails = new HashSet<string>(existingMembers.Select(m => m.Email).Where(e => !string.IsNullOrEmpty(e)), StringComparer.OrdinalIgnoreCase);
            var existingMobiles = new HashSet<string>(existingMembers.Select(m => m.MobileNo).Where(mb => !string.IsNullOrEmpty(mb)), StringComparer.OrdinalIgnoreCase);

            // Also track within-batch to catch intra-batch duplicates
            var batchEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var batchNIDs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var batchMobiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var batchMembers = check.Members;
            var batchTransactionIds = new HashSet<string>(StringComparer.Ordinal);

            foreach (var row in rows)
            {
                Member? rowMember = null;
                try
                {
                    string rowNID = string.Empty;
                    foreach (var map in mapping)
                    {
                        if (map.Value.Equals(nameof(Member.NID)) && headers.TryGetValue(map.Key, out var colIndex))
                        {
                            rowNID = row.Cell(colIndex).Value.ToString().Trim();
                            break;
                        }
                    }

                    bool isUpdate = false;
                    Member member;

                    // Checked first: two rows for one existing member would share a tracked entity.
                    if (!string.IsNullOrWhiteSpace(rowNID) && batchNIDs.Contains(rowNID))
                    {
                        AddRowError(result, row.RowNumber(), KeyFor(nameof(Member.NID)), $"Duplicate NID '{rowNID}' within the uploaded file.");
                        result.FailureCount++;
                        continue;
                    }
                    else if (!string.IsNullOrWhiteSpace(rowNID) && existingMembersByNID.TryGetValue(rowNID, out var existingMember))
                    {
                        member = existingMember;
                        isUpdate = true;

                        // Like insert, set default flags to update
                        member.Status = Enums.MembershipStatus.Active;
                        member.EmailVerified = true;
                        member.ApprovedDate = DateTime.UtcNow;
                        member.AppliedDate = DateTime.UtcNow;
                        member.LastUpdateDate = DateTime.UtcNow;
                        if (member.DateOfBirth == default)
                        {
                            member.DateOfBirth = DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc);
                        }
                    }
                    else
                    {
                        member = new Member
                        {
                            Status = Enums.MembershipStatus.Active,
                            EmailVerified = true,
                            AppliedDate = DateTime.UtcNow,
                            ApprovedDate = DateTime.UtcNow,
                            LastUpdateDate = DateTime.UtcNow,
                            // PostgreSQL requires Kind=Utc; default(DateTime) is Unspecified
                            DateOfBirth = DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc),
                            FullName = "",
                            NID = string.IsNullOrWhiteSpace(rowNID) ? "" : rowNID,
                            Email = ""
                        };
                    }
                    rowMember = member;

                    string? externalId = null;
                    string? originalEmail = isUpdate ? member.Email : null;
                    string? originalMobile = isUpdate ? member.MobileNo : null;
                    var paymentValues = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                    var badValues = new List<(string Key, string Message)>();
                    var suppliedTargets = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                    // Apply column mapping from Excel
                    foreach (var map in mapping)
                    {
                        if (headers.TryGetValue(map.Key, out var colIndex))
                        {
                            var cellValue = row.Cell(colIndex).Value.ToString().Trim();
                            if (map.Value.Equals("ID", StringComparison.OrdinalIgnoreCase))
                            { externalId = cellValue; continue; }
                            if (PaymentTargets.Contains(map.Value))
                            { paymentValues[map.Value] = PaymentCellText(row.Cell(colIndex)); continue; }
                            if (cellValue.Length == 0) continue;
                            suppliedTargets.Add(map.Value);
                            // Date cells need a fixed format; their plain text depends on the server's culture.
                            var text = map.Value == nameof(Member.DateOfBirth) ? PaymentCellText(row.Cell(colIndex)) : cellValue;
                            if (!SetPropertyValue(member, map.Value, text, orgConfig.Branding.InstitutionName))
                                badValues.Add((map.Key, UnreadableValue(map.Value, cellValue)));
                        }
                    }
                    foreach (var target in PaymentTargets)
                    {
                        if (string.IsNullOrEmpty(paymentValues.GetValueOrDefault(target))
                            && defaultValues.TryGetValue(target, out var paymentDefault) && !string.IsNullOrWhiteSpace(paymentDefault))
                            paymentValues[target] = paymentDefault.Trim();
                    }
                    var payment = string.IsNullOrEmpty(paymentValues.GetValueOrDefault(Constants.MemberImport.PaymentAmountTarget))
                        ? null
                        : new ImportPaymentRow(
                            paymentValues[Constants.MemberImport.PaymentAmountTarget],
                            paymentValues.GetValueOrDefault(Constants.MemberImport.PaymentTransactionIdTarget),
                            paymentValues.GetValueOrDefault(Constants.MemberImport.PaymentDateTarget),
                            paymentValues.GetValueOrDefault(Constants.MemberImport.PaymentCategoryTarget));

                    // Apply user-configured default values for any still-empty fields
                    foreach (var def in defaultValues)
                    {
                        if (!string.IsNullOrEmpty(def.Value) && !suppliedTargets.Contains(def.Key)
                            && string.IsNullOrEmpty(GetPropertyValue(member, def.Key))
                            && !SetPropertyValue(member, def.Key, def.Value, orgConfig.Branding.InstitutionName))
                            badValues.Add((KeyFor(def.Key), UnreadableValue(def.Key, def.Value)));
                    }

                    if (badValues.Count > 0)
                    {
                        if (isUpdate) await DiscardRowChangesAsync(member, cancellationToken);
                        foreach (var bad in badValues)
                            AddRowError(result, row.RowNumber(), bad.Key, bad.Message);
                        result.FailureCount++;
                        continue;
                    }

                    var rowTag = $"Row {row.RowNumber()}";

                    // ── REQUIRED: FullName (cannot be auto-generated meaningfully) ──────────
                    if (string.IsNullOrWhiteSpace(member.FullName))
                    {
                        if (isUpdate) await DiscardRowChangesAsync(member, cancellationToken);
                        AddRowError(result, row.RowNumber(), KeyFor(nameof(Member.FullName)), "Missing Full Name.");
                        result.FailureCount++;
                        continue;
                    }

                    // ── AUTO-FILL non-nullable string fields with traceable defaults ────────
                    if (string.IsNullOrWhiteSpace(member.FatherName)) { member.FatherName = $"{Constants.Defaults.ImportPrefix}-Father-{row.RowNumber()}"; result.Errors.Add($"{rowTag}: FatherName missing — set to '{member.FatherName}'"); }
                    if (string.IsNullOrWhiteSpace(member.MotherName)) { member.MotherName = $"{Constants.Defaults.ImportPrefix}-Mother-{row.RowNumber()}"; result.Errors.Add($"{rowTag}: MotherName missing — set to '{member.MotherName}'"); }
                    if (string.IsNullOrWhiteSpace(member.PresentAddress)) { member.PresentAddress = $"{Constants.Defaults.ImportPrefix}-{Constants.Defaults.UnknownValue}"; result.Errors.Add($"{rowTag}: PresentAddress missing — set to '{member.PresentAddress}'"); }
                    if (string.IsNullOrWhiteSpace(member.PermanentAddress)) { member.PermanentAddress = member.PresentAddress; result.Errors.Add($"{rowTag}: PermanentAddress missing — copied from PresentAddress"); }
                    if (string.IsNullOrWhiteSpace(member.EmergencyContactName)) { member.EmergencyContactName = $"{Constants.Defaults.ImportPrefix}-{Constants.Defaults.UnknownValue}"; result.Errors.Add($"{rowTag}: EmergencyContactName missing — set to '{member.EmergencyContactName}'"); }
                    if (string.IsNullOrWhiteSpace(member.EmergencyContactRelation)) { member.EmergencyContactRelation = Constants.Defaults.UnknownValue; result.Errors.Add($"{rowTag}: EmergencyContactRelation missing — set to '{Constants.Defaults.UnknownValue}'"); }
                    if (string.IsNullOrWhiteSpace(member.EmergencyContactPhone)) { member.EmergencyContactPhone = $"{Constants.Defaults.ImportPrefix}-{Constants.Defaults.UnknownValue}"; result.Errors.Add($"{rowTag}: EmergencyContactPhone missing — set to '{member.EmergencyContactPhone}'"); }
                    //                     if (string.IsNullOrWhiteSpace(member.HighestCertificate))  { member.HighestCertificate = Enums.Degree.HSC.ToString();                                   result.Errors.Add($"{rowTag}: HighestCertificate missing — defaulted to '{Enums.Degree.HSC}'"); }
                    //                     if (string.IsNullOrWhiteSpace(member.HighestCertificateGroup))   { member.HighestCertificateGroup = Constants.Defaults.UnknownValue;                    result.Errors.Add($"{rowTag}: HighestCertificateGroup missing — defaulted to '{Constants.Defaults.UnknownValue}'"); }
                    //                     if (string.IsNullOrWhiteSpace(member.HighestCertificateSubject)) { member.HighestCertificateSubject = "None";                     result.Errors.Add($"{rowTag}: HighestCertificateSubject missing — defaulted to 'None'"); }
                    //                     if (string.IsNullOrWhiteSpace(member.GHCLastCertificate))  { member.GHCLastCertificate = Enums.Degree.HSC.ToString();                                   result.Errors.Add($"{rowTag}: GHCLastCertificate missing — defaulted to '{Enums.Degree.HSC}'"); }
                    //                     if (string.IsNullOrWhiteSpace(member.GHCLastCertificateGroup))   { member.GHCLastCertificateGroup = Constants.Defaults.UnknownValue;                    result.Errors.Add($"{rowTag}: GHCLastCertificateGroup missing — defaulted to '{Constants.Defaults.UnknownValue}'"); }
                    //                     if (string.IsNullOrWhiteSpace(member.GHCLastCertificateSubject)) { member.GHCLastCertificateSubject = "None";                     result.Errors.Add($"{rowTag}: GHCLastCertificateSubject missing — defaulted to 'None'"); }
                    //                     if (string.IsNullOrWhiteSpace(member.ProfessionalSector))  { member.ProfessionalSector = Constants.Defaults.UnknownValue;                               result.Errors.Add($"{rowTag}: ProfessionalSector missing — defaulted to '{Constants.Defaults.UnknownValue}'"); }
                    //                     if (string.IsNullOrWhiteSpace(member.Designation))         { member.Designation = Constants.Defaults.UnknownValue;                                       result.Errors.Add($"{rowTag}: Designation missing — defaulted to '{Constants.Defaults.UnknownValue}'"); }

                    // ── UNIQUE: Email (auto-generate from NID if missing) ─────────────────
                    if (string.IsNullOrWhiteSpace(member.Email))
                    {
                        var id = !string.IsNullOrWhiteSpace(member.NID) ? member.NID.Trim() : $"row{row.RowNumber()}";
                        member.Email = $"{orgConfig.Contact.ImportEmailBase}+{id}@gmail.com";
                        result.Errors.Add($"{rowTag}: Email missing — assigned '{member.Email}'");
                    }

                    // ── UNIQUE: NID (generate traceable placeholder if missing) ───────────
                    if (string.IsNullOrWhiteSpace(member.NID))
                    {
                        member.NID = $"{Constants.Defaults.ImportPrefix}-{row.RowNumber()}-{DateTime.UtcNow.Ticks % 100000}";
                        result.Errors.Add($"{rowTag}: NID missing — assigned placeholder '{member.NID}'");
                    }

                    // ── UNIQUE: MobileNo (generate traceable placeholder if missing) ──────
                    if (string.IsNullOrWhiteSpace(member.MobileNo))
                    {
                        member.MobileNo = $"{Constants.Defaults.ImportPrefix}-{row.RowNumber()}-{DateTime.UtcNow.Ticks % 100000}";
                        result.Errors.Add($"{rowTag}: MobileNo missing — assigned placeholder '{member.MobileNo}'");
                    }

                    // Pre-generate Membership Number to avoid second DB save
                    if (string.IsNullOrWhiteSpace(member.MembershipNumber))
                    {
                        member.MembershipNumber = $"{orgConfig.Branding.MembershipNumberPrefix}{member.NID}";
                    }

                    // ── DUPLICATE RESOLUTION (DB + intra-batch) ──────────────────────────────
                    if (!isUpdate && existingMembersByNID.ContainsKey(member.NID))
                    {
                        // Match by NID found but wasn't caught earlier? (Shouldn't happen with current logic, but safety first)
                        member = existingMembersByNID[member.NID];
                        isUpdate = true;
                        rowMember = member;
                    }

                    // Spec 008 FR-2: a number held by another member would break the unique index and the whole batch save.
                    var membershipNumber = member.MembershipNumber!.Trim();
                    member.MembershipNumber = membershipNumber;
                    var heldByOther = numberOwners.TryGetValue(membershipNumber, out var ownerIds) && ownerIds.Any(id => id != member.Id);
                    if (heldByOther || batchNumbers.Contains(membershipNumber))
                    {
                        if (isUpdate) await DiscardRowChangesAsync(member, cancellationToken);
                        var numberKey = KeyFor(nameof(Member.MembershipNumber));
                        AddRowError(result, row.RowNumber(), numberKey.Length > 0 ? numberKey : KeyFor(nameof(Member.NID)),
                            $"Membership number '{membershipNumber}' already belongs to another member.");
                        result.FailureCount++;
                        continue;
                    }

                    if (!string.IsNullOrWhiteSpace(member.Email))
                    {
                        string baseEmail = member.Email;
                        int suffix = 1;
                        while (existingEmails.Contains(member.Email) || batchEmails.Contains(member.Email))
                        {
                            if (isUpdate && member.Email == originalEmail) break; // Existing member keeping their email is fine

                            var parts = baseEmail.Split('@');
                            if (parts.Length == 2)
                            {
                                member.Email = $"{parts[0]}+{suffix}@{parts[1]}";
                                suffix++;
                            }
                            else
                            {
                                member.Email = $"{baseEmail}_{suffix}";
                                suffix++;
                            }
                        }
                    }

                    if (!string.IsNullOrWhiteSpace(member.MobileNo))
                    {
                        string baseMobile = member.MobileNo;
                        int suffix = 1;
                        while (existingMobiles.Contains(member.MobileNo) || batchMobiles.Contains(member.MobileNo))
                        {
                            if (isUpdate && member.MobileNo == originalMobile) break; // Existing member keeping their mobile is fine
                            member.MobileNo = $"{baseMobile}{suffix}";
                            suffix++;
                        }
                    }

                    // Register in batch-tracking sets
                    batchNIDs.Add(member.NID);
                    if (!string.IsNullOrWhiteSpace(member.Email)) batchEmails.Add(member.Email);
                    if (!string.IsNullOrWhiteSpace(member.MobileNo)) batchMobiles.Add(member.MobileNo);
                    batchNumbers.Add(membershipNumber);

                    batchMembers.Add((member, externalId, row.RowNumber(), isUpdate, payment));

                    if (payment != null)
                    {
                        var paymentCheck = await CheckPaymentAsync(member, payment, batchTransactionIds, cancellationToken);
                        if (paymentCheck.Error != null)
                            AddRowError(result, row.RowNumber(), KeyFor(paymentCheck.Target), paymentCheck.Error);
                        else if (paymentCheck.TransactionId != null)
                            batchTransactionIds.Add(paymentCheck.TransactionId);
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    AddRowError(result, row.RowNumber(), string.Empty, $"Data error - {ex.Message}");
                    result.FailureCount++;

                    // Only a matched member is tracked, and its edits would otherwise ride along with the batch save.
                    if (rowMember is { Id: > 0 } && !await TryDiscardRowChangesAsync(rowMember, cancellationToken))
                        return RefuseFile(check, $"Row {row.RowNumber()}: its changes could not be undone, so the check stopped. Run the import again.");
                }
            }

            // A username held by another account would fail the user insert and roll back the whole run.
            var batchUsernames = batchMembers.Select(b => b.Member.NID).ToList();
            var takenUsernames = await _db.Users
                .Where(u => batchUsernames.Contains(u.Username))
                .Select(u => new { u.Username, u.MemberId })
                .ToListAsync(cancellationToken);
            foreach (var item in batchMembers.ToList())
            {
                if (!takenUsernames.Any(u => string.Equals(u.Username, item.Member.NID, StringComparison.Ordinal) && u.MemberId != item.Member.Id))
                    continue;
                batchMembers.Remove(item);
                AddRowError(result, item.RowNum, KeyFor(nameof(Member.NID)), $"Username '{item.Member.NID}' belongs to another account.");
                result.FailureCount++;
                if (item.IsUpdate && !await TryDiscardRowChangesAsync(item.Member, cancellationToken))
                    return RefuseFile(check, $"Row {item.RowNum}: its changes could not be undone, so the check stopped. Run the import again.");
            }

            return check;
        }

        private static ImportCheck RefuseFile(ImportCheck check, string message)
        {
            check.Result.Errors.Add(message);
            check.Result.CellErrors.Add(new MemberImportCellErrorDto { Message = message });
            return check;
        }

        // sheetRow is the worksheet row, which is one more than the data row index.
        private static void AddRowError(MemberImportResultDto result, int sheetRow, string columnKey, string message)
        {
            result.Errors.Add($"Row {sheetRow}: {message}");
            result.CellErrors.Add(new MemberImportCellErrorDto { RowIndex = sheetRow - 1, ColumnKey = columnKey, Message = message });
        }

        private sealed class ImportCheck
        {
            public MemberImportResultDto Result { get; } = new();
            public List<(Member Member, string? ExternalId, int RowNum, bool IsUpdate, ImportPaymentRow? Payment)> Members { get; } = new();
            public List<MemberImportColumnDto> Columns { get; set; } = new();
            public List<MemberImportPreviewRowDto> Rows { get; set; } = new();
        }

        private sealed record PaymentCheck(
            string? Error, string Target, decimal Amount = 0, Enums.FinancialCategory Category = default,
            DateTime? PaidOn = null, string? TransactionId = null, bool AlreadyPresent = false);

        // Reads only. Spec 008 FR-3: a rerun matches on (MemberId, TransactionId), else on (MemberId, category, amount, date).
        private async Task<PaymentCheck> CheckPaymentAsync(
            Member member, ImportPaymentRow payment, HashSet<string> batchTransactionIds, CancellationToken cancellationToken)
        {
            var culture = System.Globalization.CultureInfo.InvariantCulture;
            if (!decimal.TryParse(payment.Amount, System.Globalization.NumberStyles.Number, culture, out var amount) || amount <= 0)
                return new($"Payment amount '{payment.Amount}' is not a positive number.", Constants.MemberImport.PaymentAmountTarget);

            var category = Enums.FinancialCategory.MembershipFee;
            if (!string.IsNullOrWhiteSpace(payment.Category)
                && (!Enum.TryParse(payment.Category, ignoreCase: true, out category) || !Enum.IsDefined(category)))
                return new($"Payment category '{payment.Category}' is not known.", Constants.MemberImport.PaymentCategoryTarget);

            DateTime? paidOn = null;
            if (!string.IsNullOrWhiteSpace(payment.Date))
            {
                if (!DateTime.TryParseExact(payment.Date, Constants.MemberImport.PaymentDateFormats, culture, System.Globalization.DateTimeStyles.None, out var exact))
                    return new($"Payment date '{payment.Date}' is not a date.", Constants.MemberImport.PaymentDateTarget);
                paidOn = DateTime.SpecifyKind(exact.Date, DateTimeKind.Utc);
            }

            var payments = _db.PaymentHistories.IgnoreQueryFilters().Where(p => !p.IsArchived);
            var transactionId = payment.TransactionId?.Trim();
            if (!string.IsNullOrEmpty(transactionId))
            {
                var owner = await payments.Where(p => p.TransactionId == transactionId)
                    .Select(p => new { p.MemberId }).FirstOrDefaultAsync(cancellationToken);
                // Same member and same ID means this row was imported before, so it is not an error.
                if (owner != null && owner.MemberId == member.Id) return new(null, string.Empty, AlreadyPresent: true);
                if (owner != null || batchTransactionIds.Contains(transactionId))
                    return new($"Transaction ID '{transactionId}' is already used by another payment.", Constants.MemberImport.PaymentTransactionIdTarget);
                return new(null, string.Empty, amount, category, paidOn, transactionId);
            }

            if (paidOn == null)
                return new("Payment has neither a transaction ID nor a date.", Constants.MemberImport.PaymentDateTarget);

            var dayEnd = paidOn.Value.AddDays(1);
            var alreadyImported = await payments.AnyAsync(p => p.MemberId == member.Id && p.FinancialCategory == category
                && p.Amount == amount && p.PaidAt >= paidOn.Value && p.PaidAt < dayEnd, cancellationToken);
            return alreadyImported ? new(null, string.Empty, AlreadyPresent: true) : new(null, string.Empty, amount, category, paidOn);
        }

        // Photos are stored only after the commit, so a rolled-back run leaves no files behind.
        private async Task SavePhotosAsync(List<Microsoft.AspNetCore.Http.IFormFile> photos, IEnumerable<(Member Member, string? ExternalId)> members, MemberImportResultDto result, CancellationToken cancellationToken)
        {
            if (photos.Count == 0) return;
            var savedPhotos = new List<string>();
            try
            {
                foreach (var (member, externalId) in members)
                {
                    // Matched by registration ID, NID or mobile number.
                    var names = new[] { externalId, member.NID, member.MobileNo }.Where(n => !string.IsNullOrWhiteSpace(n)).ToArray();
                    var photoFile = photos.FirstOrDefault(p => names.Contains(Path.GetFileNameWithoutExtension(p.FileName), StringComparer.OrdinalIgnoreCase));
                    if (photoFile == null) continue;
                    try
                    {
                        var path = await _storage.SaveFileAsync(photoFile.OpenReadStream(), photoFile.FileName, member.Id, Enums.FileUploadType.Photo, cancellationToken);
                        member.PhotoPath = path;
                        savedPhotos.Add(path);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        _logger.LogWarning(ex, "Failed to save photo for member {MemberId}", member.Id);
                    }
                }
                if (savedPhotos.Count > 0) await _db.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Imported members were saved, but their photo paths were not");
                foreach (var path in savedPhotos)
                {
                    try { await _storage.DeleteFileAsync(path, CancellationToken.None); }
                    catch (Exception deleteEx) { _logger.LogWarning(deleteEx, "Could not remove photo {Path} after a failed import", path); }
                }
                result.Errors.Add("Members were saved, but their photos could not be stored.");
                if (ex is OperationCanceledException) throw;
            }
        }

        private static MemberImportResultDto StopBeforeSaving(MemberImportResultDto result, int pendingRows, string error)
        {
            result.FailureCount += pendingRows;
            result.SuccessCount = 0;
            result.Errors.Add(error);
            var counts = new ImportCounts();
            counts.Members.Skipped = result.FailureCount;
            result.Tables = counts.ToDtos();
            return result;
        }

        private async Task<bool> TryDiscardRowChangesAsync(Member member, CancellationToken cancellationToken)
        {
            try
            {
                await DiscardRowChangesAsync(member, cancellationToken);
                return true;
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Could not undo the changes of member {MemberId}; the import stops", member.Id);
                _db.ChangeTracker.Clear();
                return false;
            }
        }

        // A rejected update row must leave the member as it was. Reload alone keeps new child records in the collections.
        private async Task DiscardRowChangesAsync(Member member, CancellationToken cancellationToken)
        {
            foreach (var record in member.AcademicHistory.Where(r => r.Id == 0).ToList())
            {
                _db.Entry(record).State = EntityState.Detached;
                member.AcademicHistory.Remove(record);
            }
            foreach (var record in member.ProfessionalHistory.Where(r => r.Id == 0).ToList())
            {
                _db.Entry(record).State = EntityState.Detached;
                member.ProfessionalHistory.Remove(record);
            }
            foreach (var record in member.AcademicHistory)
                await _db.Entry(record).ReloadAsync(cancellationToken);
            foreach (var record in member.ProfessionalHistory)
                await _db.Entry(record).ReloadAsync(cancellationToken);
            await _db.Entry(member).ReloadAsync(cancellationToken);
        }

        private static readonly HashSet<string> PaymentTargets = new(StringComparer.OrdinalIgnoreCase)
        {
            Constants.MemberImport.PaymentAmountTarget,
            Constants.MemberImport.PaymentTransactionIdTarget,
            Constants.MemberImport.PaymentDateTarget,
            Constants.MemberImport.PaymentCategoryTarget,
        };

        private sealed record ImportPaymentRow(string Amount, string? TransactionId, string? Date, string? Category);

        private enum PaymentOutcome { Added, AlreadyPresent, Rejected }

        private sealed class TableCount
        {
            public int Inserted;
            public int Updated;
            public int Skipped;

            public void Count(EntityState state)
            {
                if (state == EntityState.Added) Inserted++;
                else if (state == EntityState.Modified) Updated++;
                else if (state == EntityState.Unchanged) Skipped++;
            }
        }

        private sealed class ImportCounts
        {
            public TableCount Members { get; } = new();
            public TableCount AcademicRecords { get; } = new();
            public TableCount ProfessionalRecords { get; } = new();
            public TableCount PaymentHistories { get; } = new();
            public TableCount Users { get; } = new();
            public TableCount UserRoles { get; } = new();

            public List<MemberImportTableCountDto> ToDtos() =>
            [
                Dto(nameof(ApplicationDbContext.Members), Members),
                Dto(nameof(ApplicationDbContext.AcademicRecords), AcademicRecords),
                Dto(nameof(ApplicationDbContext.ProfessionalRecords), ProfessionalRecords),
                Dto(nameof(ApplicationDbContext.PaymentHistories), PaymentHistories),
                Dto(nameof(ApplicationDbContext.Users), Users),
                Dto(Constants.MemberImport.UserRolesTable, UserRoles),
            ];

            private static MemberImportTableCountDto Dto(string table, TableCount count) =>
                new() { Table = table, Inserted = count.Inserted, Updated = count.Updated, Skipped = count.Skipped };
        }

        private static XLWorkbook OpenWorkbook(Microsoft.AspNetCore.Http.IFormFile file)
        {
            if (!Path.GetExtension(file.FileName).Equals(Constants.MemberImport.CsvExtension, StringComparison.OrdinalIgnoreCase))
                return new XLWorkbook(file.OpenReadStream());

            var workbook = new XLWorkbook();
            var sheet = workbook.Worksheets.Add("Import");
            using var reader = new StreamReader(file.OpenReadStream(), System.Text.Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            var rowNumber = 1;
            foreach (var fields in ReadCsvRecords(reader))
            {
                for (var i = 0; i < fields.Count; i++)
                {
                    // Cells stay text so an NID like 0012345 keeps its leading zeros.
                    if (fields[i].Length > 0) sheet.Cell(rowNumber, i + 1).SetValue(fields[i]);
                }
                rowNumber++;
            }
            return workbook;
        }

        // RFC 4180: quoted fields may hold commas, line breaks and "" for a quote.
        public static IEnumerable<List<string>> ReadCsvRecords(TextReader reader)
        {
            var fields = new List<string>();
            var field = new System.Text.StringBuilder();
            var inQuotes = false;
            var anyChar = false;
            int c;
            while ((c = reader.Read()) != -1)
            {
                anyChar = true;
                var ch = (char)c;
                if (inQuotes)
                {
                    if (ch != '"') { field.Append(ch); continue; }
                    if (reader.Peek() == '"') { reader.Read(); field.Append('"'); }
                    else inQuotes = false;
                    continue;
                }
                switch (ch)
                {
                    // A quote opens a quoted field only at its start; elsewhere it is text.
                    case '"' when field.Length == 0: inQuotes = true; break;
                    case ',': fields.Add(field.ToString()); field.Clear(); break;
                    case '\r' when reader.Peek() == '\n': break;
                    case '\r':
                    case '\n':
                        fields.Add(field.ToString()); field.Clear();
                        yield return fields;
                        fields = new List<string>();
                        anyChar = false;
                        break;
                    default: field.Append(ch); break;
                }
            }
            if (anyChar)
            {
                fields.Add(field.ToString());
                yield return fields;
            }
        }

        private static string PaymentCellText(IXLCell cell)
        {
            var value = cell.Value;
            if (value.IsDateTime) return value.GetDateTime().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            if (value.IsNumber) return value.GetNumber().ToString(System.Globalization.CultureInfo.InvariantCulture);
            return value.ToString().Trim();
        }

        private async Task<PaymentOutcome> AddImportedPaymentAsync(
            Member member, ImportPaymentRow payment, int rowNum, HashSet<string> batchTransactionIds,
            MemberImportResultDto result, CancellationToken cancellationToken)
        {
            // Checked again because another import or a payment may have landed since the file was checked.
            var check = await CheckPaymentAsync(member, payment, batchTransactionIds, cancellationToken);
            if (check.Error != null)
            {
                result.Errors.Add($"Row {rowNum}: {check.Error} Payment not imported.");
                return PaymentOutcome.Rejected;
            }
            if (check.AlreadyPresent) return PaymentOutcome.AlreadyPresent;

            var transactionId = check.TransactionId;
            if (transactionId == null)
            {
                var payments = _db.PaymentHistories.IgnoreQueryFilters().Where(p => !p.IsArchived);
                var baseId = $"{Constants.Defaults.ImportPrefix}-{member.NID}-{check.PaidOn!.Value:yyyyMMdd}";
                transactionId = baseId;
                for (var suffix = 2; batchTransactionIds.Contains(transactionId)
                    || await payments.AnyAsync(p => p.TransactionId == transactionId, cancellationToken); suffix++)
                    transactionId = $"{baseId}-{suffix}";
            }

            batchTransactionIds.Add(transactionId);
            _db.PaymentHistories.Add(new PaymentHistory
            {
                MemberId = member.Id,
                TransactionId = transactionId,
                Amount = check.Amount,
                PaidAt = check.PaidOn ?? DateTime.UtcNow,
                Status = Enums.PaymentStatus.Pending,
                FinancialCategory = check.Category,
                PaymentMethod = Enums.PaymentMethod.ManualReceipt,
                Notes = Constants.MemberImport.ImportedPaymentNote,
            });
            return PaymentOutcome.Added;
        }

        private string? GetPropertyValue(Member member, string propName)
        {
            return propName switch
            {
                nameof(Member.FullName) => member.FullName,
                nameof(Member.Email) => member.Email,
                nameof(Member.MobileNo) => member.MobileNo,
                nameof(Member.NID) => member.NID,
                nameof(Member.FatherName) => member.FatherName,
                nameof(Member.MotherName) => member.MotherName,
                nameof(Member.DateOfBirth) => member.DateOfBirth == default ? null : member.DateOfBirth.ToString("yyyy-MM-dd"),
                nameof(Member.Gender) => member.Gender == Enums.Gender.None ? null : member.Gender.ToString(),
                nameof(Member.BloodGroup) => member.BloodGroup == Enums.BloodGroup.Unknown ? null : member.BloodGroup.ToString(),
                // A new member starts as General, which a configured default may replace.
                nameof(Member.MembershipType) => member.Id == 0 ? null : member.MembershipType.ToString(),
                "GHCLastCertificatePassingYear" => member.AcademicHistory.FirstOrDefault(a => a.IsOrgProfile)?.PassingYear.ToString(),
                nameof(Member.MembershipNumber) => member.MembershipNumber,
                "Designation" => member.ProfessionalHistory.FirstOrDefault(p => p.IsCurrent)?.Designation,
                "ProfessionalSector" => member.ProfessionalHistory.FirstOrDefault(p => p.IsCurrent)?.Sector,
                nameof(Member.PresentAddress) => member.PresentAddress,
                nameof(Member.PermanentAddress) => member.PermanentAddress,
                nameof(Member.EmergencyContactName) => member.EmergencyContactName,
                nameof(Member.EmergencyContactRelation) => member.EmergencyContactRelation,
                nameof(Member.EmergencyContactPhone) => member.EmergencyContactPhone,
                "HighestCertificate" => member.AcademicHistory.FirstOrDefault(a => !a.IsOrgProfile)?.Degree,
                "HighestCertificateGroup" => member.AcademicHistory.FirstOrDefault(a => !a.IsOrgProfile)?.Subject,
                // Year 0 means none was given, so a default may still fill it.
                "HighestCertificatePassingYear" => member.AcademicHistory.FirstOrDefault(a => !a.IsOrgProfile && a.Degree != "HSC" && a.PassingYear > 0)?.PassingYear.ToString(),
                "GHCLastCertificate" => member.AcademicHistory.FirstOrDefault(a => a.IsOrgProfile)?.Degree,
                "HSCAdmissionYear" => member.AcademicHistory.FirstOrDefault(a => !a.IsOrgProfile && a.Degree == "HSC")?.AdmissionYear.ToString(),
                "GHCAdmissionYear" => member.AcademicHistory.FirstOrDefault(a => a.IsOrgProfile)?.AdmissionYear.ToString(),
                nameof(Member.TShirtSize) => member.TShirtSize,
                nameof(Member.Category) => member.Category == Enums.MemberCategory.None ? null : member.Category.ToString(),
                _ => null
            };
        }

        // False means the value could not be read, so the row has to be refused.
        private bool SetPropertyValue(Member member, string propName, string value, string institutionName)
        {
            if (string.IsNullOrEmpty(value)) return true;

            switch (propName)
            {
                case nameof(Member.FullName): member.FullName = value; break;
                case nameof(Member.Email): member.Email = value.Trim().ToLower(); break;
                case nameof(Member.MobileNo): member.MobileNo = value; break;
                case nameof(Member.NID): member.NID = value; break;
                case nameof(Member.FatherName): member.FatherName = value; break;
                case nameof(Member.MotherName): member.MotherName = value; break;
                case "GHCLastCertificatePassingYear":
                    if (!int.TryParse(value, out var yr)) return false;
                    GetGhcRecord(member, institutionName).PassingYear = yr; break;
                case "HighestCertificatePassingYear":
                    if (!int.TryParse(value, out var yrHighest)) return false;
                    GetHighestRecord(member).PassingYear = yrHighest; break;
                case "HSCAdmissionYear":
                    if (!int.TryParse(value, out var yrHsc)) return false;
                    GetHscRecord(member).AdmissionYear = yrHsc; break;
                case "GHCAdmissionYear":
                    if (!int.TryParse(value, out var yrGhc)) return false;
                    GetGhcRecord(member, institutionName).AdmissionYear = yrGhc; break;
                case nameof(Member.DateOfBirth):
                    if (!DateTime.TryParseExact(value, Constants.MemberImport.PaymentDateFormats, System.Globalization.CultureInfo.InvariantCulture,
                            System.Globalization.DateTimeStyles.None, out var dob))
                        return false;
                    member.DateOfBirth = DateTime.SpecifyKind(dob, DateTimeKind.Utc); break;
                case nameof(Member.MembershipNumber): member.MembershipNumber = value; break;
                case "Designation":
                    GetCurrentProfessionalRecord(member).Designation = value; break;
                case "ProfessionalSector":
                    GetCurrentProfessionalRecord(member).Sector = value; break;
                case nameof(Member.PresentAddress): member.PresentAddress = value; break;
                case nameof(Member.PermanentAddress): member.PermanentAddress = value; break;
                case "HighestCertificate":
                    GetHighestRecord(member).Degree = value; break;
                case "HighestCertificateGroup":
                case "HighestCertificateSubject":
                    GetHighestRecord(member).Subject = value; break;
                case "GHCLastCertificate":
                    GetGhcRecord(member, institutionName).Degree = value; break;
                case "GHCLastCertificateGroup":
                case "GHCLastCertificateSubject":
                    GetGhcRecord(member, institutionName).Subject = value; break;
                case nameof(Member.EmergencyContactName): member.EmergencyContactName = value; break;
                case nameof(Member.EmergencyContactRelation): member.EmergencyContactRelation = value; break;
                case nameof(Member.EmergencyContactPhone): member.EmergencyContactPhone = value; break;
                case nameof(Member.TShirtSize): member.TShirtSize = value; break;
                case nameof(Member.Gender):
                    if (!TryReadEnum<Enums.Gender>(value, out var gender)) return false;
                    member.Gender = gender; break;
                case nameof(Member.BloodGroup):
                    // Spreadsheets usually hold "A+" or "O-" rather than the enum name.
                    var group = value.Replace("+", "Positive").Replace("-", "Negative");
                    if (!TryReadEnum<Enums.BloodGroup>(group, out var bg)) return false;
                    member.BloodGroup = bg; break;
                case nameof(Member.MembershipType):
                    if (!TryReadEnum<Enums.MembershipType>(value, out var mt)) return false;
                    member.MembershipType = mt; break;
                case nameof(Member.Category):
                    if (!TryReadEnum<Enums.MemberCategory>(value, out var cat)) return false;
                    member.Category = cat; break;
            }
            return true;
        }

        // Enum.TryParse also accepts any number, so the result is checked against the named values.
        private static bool TryReadEnum<T>(string value, out T parsed) where T : struct, Enum =>
            Enum.TryParse(value.Replace(" ", string.Empty), ignoreCase: true, out parsed) && Enum.IsDefined(parsed);

        private static string UnreadableValue(string property, string value) => property switch
        {
            nameof(Member.DateOfBirth) => $"Date of birth '{value}' is not a date. Use dd-MM-yyyy.",
            nameof(Member.Gender) => $"Gender '{value}' is not known.",
            nameof(Member.BloodGroup) => $"Blood group '{value}' is not known.",
            nameof(Member.MembershipType) => $"Membership type '{value}' is not known.",
            nameof(Member.Category) => $"Category '{value}' is not known.",
            _ => $"'{value}' is not a year."
        };

        private AcademicRecord GetGhcRecord(Member member, string institutionName)
        {
            var record = member.AcademicHistory.FirstOrDefault(a => a.IsOrgProfile);
            if (record == null)
            {
                record = new AcademicRecord
                {
                    IsOrgProfile = true,
                    InstitutionName = institutionName,
                    Degree = "HSC",
                    Subject = "None"
                };
                member.AcademicHistory.Add(record);
            }
            return record;
        }

        private AcademicRecord GetHscRecord(Member member)
        {
            var record = member.AcademicHistory.FirstOrDefault(a => a.Degree == "HSC");
            if (record == null)
            {
                record = new AcademicRecord { IsOrgProfile = false, InstitutionName = "Unknown", Degree = "HSC", Subject = "None" };
                member.AcademicHistory.Add(record);
            }
            return record;
        }

        private AcademicRecord GetHighestRecord(Member member)
        {
            // If they are updating highest, we might just assume it's a non-GHC one or create new
            var record = member.AcademicHistory.FirstOrDefault(a => !a.IsOrgProfile && a.Degree != "HSC");
            if (record == null)
            {
                record = new AcademicRecord { IsOrgProfile = false, InstitutionName = "Unknown", Degree = "Other", Subject = "None" };
                member.AcademicHistory.Add(record);
            }
            return record;
        }

        private ProfessionalRecord GetCurrentProfessionalRecord(Member member)
        {
            var record = member.ProfessionalHistory.FirstOrDefault(p => p.IsCurrent);
            if (record == null)
            {
                record = new ProfessionalRecord { IsCurrent = true, OrganizationName = "Unknown", Designation = "Unknown", StartDate = DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc) };
                member.ProfessionalHistory.Add(record);
            }
            return record;
        }
    }
}
