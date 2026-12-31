using ClosedXML.Excel;
using FluentAssertions;
using GHCAA.Application.DTOs;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using System.Text.Json;

namespace GHCAA.Tests.Services;

// Coverage for the bulk member import — the largest previously-untested unit in the backend.
// Exercises the real ClosedXML path with in-memory workbooks rather than mocking the reader,
// so the header/mapping/validation/de-duplication logic is genuinely executed.
[TestFixture]
public class MemberImportServiceTests : TestBase
{
    private Mock<IFileStorageService> _storage = null!;
    private Mock<IUserService> _userService = null!;
    private Mock<IOrgConfigService> _orgConfig = null!;
    private MemberImportService _service = null!;

    // Matches the values profiles/ghc/org-config.json serves, so import behavior
    // under test stays the same as before ImportEmailBase/MembershipNumberPrefix moved to org-config.
    private static readonly OrgConfigDto TestOrgConfig = new()
    {
        Branding = new BrandingDto { MembershipNumberPrefix = "GHC-" },
        Contact = new ContactDto { ImportEmailBase = "haragangian" }
    };

    [SetUp]
    public void Setup()
    {
        _storage = new Mock<IFileStorageService>();
        _userService = new Mock<IUserService>();
        _orgConfig = new Mock<IOrgConfigService>();
        _orgConfig.Setup(x => x.GetConfigAsync()).ReturnsAsync(TestOrgConfig);
        _service = new MemberImportService(
            _context, _storage.Object, _userService.Object, new Mock<ILogger<MemberImportService>>().Object, _orgConfig.Object);
    }

    // ---- helpers -------------------------------------------------------------------

    private static IFormFile BuildWorkbook(string[] headers, params string[][] rows)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Sheet1");

        for (var c = 0; c < headers.Length; c++)
            ws.Cell(1, c + 1).Value = headers[c];

        for (var r = 0; r < rows.Length; r++)
            for (var c = 0; c < rows[r].Length; c++)
                ws.Cell(r + 2, c + 1).Value = rows[r][c];

        var ms = new MemoryStream();
        wb.SaveAs(ms);
        ms.Position = 0;
        return new FormFile(ms, 0, ms.Length, "ExcelFile", "members.xlsx");
    }

    private static MemberImportRequestDto Request(
        IFormFile file,
        Dictionary<string, string> mapping,
        Dictionary<string, string>? defaults = null) => new()
        {
            ExcelFile = file,
            ColumnMappingJson = JsonSerializer.Serialize(mapping),
            DefaultValuesJson = JsonSerializer.Serialize(defaults ?? new Dictionary<string, string>())
        };

    private static Dictionary<string, string> StandardMapping() => new()
    {
        ["Name"] = nameof(Member.FullName),
        ["NationalId"] = nameof(Member.NID),
        ["Mail"] = nameof(Member.Email),
        ["Mobile"] = nameof(Member.MobileNo)
    };

    // ---- guard clauses -------------------------------------------------------------

    [Test]
    public async Task ImportMembersAsync_ReturnsError_WhenMappingJsonIsInvalid()
    {
        var request = new MemberImportRequestDto
        {
            ExcelFile = BuildWorkbook(["Name"], ["Someone"]),
            ColumnMappingJson = "{ not valid json",
            DefaultValuesJson = "{}"
        };

        var result = await _service.ImportMembersAsync(request);

        result.SuccessCount.Should().Be(0);
        result.Errors.Should().ContainSingle().Which.Should().Contain("Invalid mapping configuration");
    }

    [Test]
    public async Task ImportMembersAsync_ReturnsError_WhenFileHasOnlyHeaders()
    {
        var request = Request(BuildWorkbook(["Name", "NationalId"]), StandardMapping());

        var result = await _service.ImportMembersAsync(request);

        result.SuccessCount.Should().Be(0);
        result.Errors.Should().ContainSingle().Which.Should().Contain("empty or only contains headers");
    }

    // ---- unreadable values ---------------------------------------------------------

    [TestCase(nameof(Member.DateOfBirth), "31-02-1990")]
    [TestCase(nameof(Member.Gender), "Femal")]
    [TestCase(nameof(Member.BloodGroup), "C+")]
    [TestCase(nameof(Member.MembershipType), "42")]
    [TestCase(nameof(Member.Category), "Gold")]
    [TestCase("HSCAdmissionYear", "nineteen")]
    [TestCase("HighestCertificatePassingYear", "nineteen")]
    [Category("FR-4")]
    public async Task Import_UnreadableValue_RefusesFileAndNamesTheColumn(string property, string value)
    {
        var mapping = StandardMapping();
        mapping["Extra"] = property;

        var result = await _service.ImportMembersAsync(Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile", "Extra"],
                ["Ayesha Rahman", "1990111222", "ayesha@example.com", "01711000111", value]),
            mapping));

        result.SuccessCount.Should().Be(0);
        result.CellErrors.Should().ContainSingle().Which.ColumnKey.Should().Be("Extra");
        (await _context.Members.CountAsync()).Should().Be(0);
    }

    [Test]
    [Category("FR-4")]
    public async Task Import_HighestCertificatePassingYear_IsSavedOnTheHighestRecord()
    {
        var mapping = StandardMapping();
        mapping["Degree"] = "HighestCertificate";
        mapping["Year"] = "HighestCertificatePassingYear";

        await _service.ImportMembersAsync(Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile", "Degree", "Year"],
                ["Ayesha Rahman", "1990111222", "ayesha@example.com", "01711000111", "Masters", "2012"]),
            mapping));

        var record = await _context.Set<AcademicRecord>().SingleAsync();
        record.Degree.Should().Be("Masters");
        record.PassingYear.Should().Be(2012);
    }

    [Test]
    [Category("FR-24")]
    public async Task Import_ThatChangesAnExistingMembersStatus_RecordsItInTheHistory()
    {
        MemberImportRequestDto Sheet() => Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile"],
                ["Ayesha Rahman", "1990111222", "ayesha@example.com", "01711000111"]),
            StandardMapping());
        await _service.ImportMembersAsync(Sheet());
        var member = await _context.Members.SingleAsync();
        member.Status = Enums.MembershipStatus.InactivePayment;
        await _context.SaveChangesAsync();

        (await _service.ImportMembersAsync(Sheet())).FailureCount.Should().Be(0);

        var change = await _context.MembershipHistories.SingleAsync(h => h.MemberId == member.Id);
        change.ChangedFrom.Should().Be(nameof(Enums.MembershipStatus.InactivePayment));
        change.ChangedTo.Should().Be(nameof(Enums.MembershipStatus.Active));
        change.Reason.Should().Be("Member import");
    }

    [Test]
    [Category("FR-4")]
    public async Task Import_ReadsSheetStyleDateAndBloodGroup_AndAppliesDefaults()
    {
        var mapping = StandardMapping();
        mapping["Born"] = nameof(Member.DateOfBirth);
        mapping["Blood"] = nameof(Member.BloodGroup);
        var defaults = new Dictionary<string, string>
        {
            [nameof(Member.Gender)] = "female",
            [nameof(Member.MembershipType)] = "Associate"
        };

        var result = await _service.ImportMembersAsync(Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile", "Born", "Blood"],
                ["Ayesha Rahman", "1990111222", "ayesha@example.com", "01711000111", "05-03-1990", "AB-"]),
            mapping, defaults));

        result.SuccessCount.Should().Be(1);
        var member = await _context.Members.AsNoTracking().SingleAsync();
        member.DateOfBirth.Date.Should().Be(new DateTime(1990, 3, 5));
        member.BloodGroup.Should().Be(Enums.BloodGroup.ABNegative);
        member.Gender.Should().Be(Enums.Gender.Female);
        member.MembershipType.Should().Be(Enums.MembershipType.Associate);
    }

    // ---- happy path ----------------------------------------------------------------

    [Test]
    public async Task ImportMembersAsync_InsertsNewMember_FromMappedColumns()
    {
        var request = Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile"],
                ["Ayesha Rahman", "1990111222", "ayesha@example.com", "01711000111"]),
            StandardMapping());

        var result = await _service.ImportMembersAsync(request);

        result.SuccessCount.Should().Be(1);

        var member = await _context.Members.FirstOrDefaultAsync(m => m.NID == "1990111222");
        member.Should().NotBeNull();
        member!.FullName.Should().Be("Ayesha Rahman");
        member.Email.Should().Be("ayesha@example.com");
        member.MobileNo.Should().Be("01711000111");
        // Imported members are treated as already-vetted, not pending applicants.
        member.Status.Should().Be(Enums.MembershipStatus.Active);
        member.EmailVerified.Should().BeTrue();
    }

    [Test]
    public async Task ImportMembersAsync_CreatesUserAccount_ForEachImportedMember()
    {
        var request = Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile"],
                ["Ayesha Rahman", "1990111222", "ayesha@example.com", "01711000111"]),
            StandardMapping());

        await _service.ImportMembersAsync(request);

        // Username and initial password are both the NID.
        _userService.Verify(x => x.CreateUserAccountAsync(
            It.IsAny<int>(), "1990111222", "1990111222", It.IsAny<CancellationToken>()), Times.Once);
    }

    // ---- validation & auto-fill ----------------------------------------------------

    [Test]
    public async Task ImportMembersAsync_RefusesFile_WhenFullNameMissing()
    {
        var before = await _context.Members.CountAsync();
        var request = Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile"],
                ["", "1990111222", "ayesha@example.com", "01711000111"]),
            StandardMapping());

        var result = await _service.ImportMembersAsync(request);

        result.SuccessCount.Should().Be(0);
        result.FailureCount.Should().Be(1);
        result.Errors.Should().Contain(e => e.Contains("Missing Full Name"));
        (await _context.Members.CountAsync()).Should().Be(before, "the invalid row must not be persisted");
    }

    [Test]
    public async Task ImportMembersAsync_AutoFillsRequiredFields_AndReportsEachSubstitution()
    {
        var request = Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile"],
                ["Ayesha Rahman", "1990111222", "ayesha@example.com", "01711000111"]),
            StandardMapping());

        var result = await _service.ImportMembersAsync(request);

        var member = await _context.Members.FirstAsync(m => m.NID == "1990111222");
        member.FatherName.Should().StartWith(Constants.Defaults.ImportPrefix);
        member.MotherName.Should().StartWith(Constants.Defaults.ImportPrefix);
        member.PresentAddress.Should().Contain(Constants.Defaults.UnknownValue);
        // PermanentAddress is copied from PresentAddress rather than given its own placeholder.
        member.PermanentAddress.Should().Be(member.PresentAddress);
        member.EmergencyContactRelation.Should().Be(Constants.Defaults.UnknownValue);

        // Substitutions are surfaced as warnings even though the row succeeded.
        result.SuccessCount.Should().Be(1);
        result.Errors.Should().Contain(e => e.Contains("FatherName missing"));
        result.Errors.Should().Contain(e => e.Contains("PermanentAddress missing"));
    }

    [Test]
    public async Task ImportMembersAsync_GeneratesTraceableEmail_WhenMissing()
    {
        var request = Request(
            BuildWorkbook(["Name", "NationalId", "Mobile"],
                ["Ayesha Rahman", "1990111222", "01711000111"]),
            new Dictionary<string, string>
            {
                ["Name"] = nameof(Member.FullName),
                ["NationalId"] = nameof(Member.NID),
                ["Mobile"] = nameof(Member.MobileNo)
            });

        var result = await _service.ImportMembersAsync(request);

        var member = await _context.Members.FirstAsync(m => m.NID == "1990111222");
        member.Email.Should().Be($"{TestOrgConfig.Contact.ImportEmailBase}+1990111222@gmail.com");
        result.Errors.Should().Contain(e => e.Contains("Email missing"));
    }

    [Test]
    public async Task ImportMembersAsync_GeneratesPlaceholderNid_WhenMissing()
    {
        var request = Request(
            BuildWorkbook(["Name", "Mail", "Mobile"],
                ["Ayesha Rahman", "ayesha@example.com", "01711000111"]),
            new Dictionary<string, string>
            {
                ["Name"] = nameof(Member.FullName),
                ["Mail"] = nameof(Member.Email),
                ["Mobile"] = nameof(Member.MobileNo)
            });

        var result = await _service.ImportMembersAsync(request);

        result.SuccessCount.Should().Be(1);
        var member = await _context.Members.FirstAsync(m => m.Email == "ayesha@example.com");
        member.NID.Should().StartWith(Constants.Defaults.ImportPrefix);
        result.Errors.Should().Contain(e => e.Contains("NID missing"));
    }

    [Test]
    public async Task ImportMembersAsync_AppliesDefaultValues_OnlyToEmptyFields()
    {
        var request = Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile", "Size"],
                ["Ayesha Rahman", "1990111222", "ayesha@example.com", "01711000111", ""]),
            new Dictionary<string, string>
            {
                ["Name"] = nameof(Member.FullName),
                ["NationalId"] = nameof(Member.NID),
                ["Mail"] = nameof(Member.Email),
                ["Mobile"] = nameof(Member.MobileNo),
                ["Size"] = nameof(Member.TShirtSize)
            },
            defaults: new Dictionary<string, string>
            {
                [nameof(Member.TShirtSize)] = "L",
                // FullName is already populated from the sheet, so the default must not win.
                [nameof(Member.FullName)] = "SHOULD NOT OVERWRITE"
            });

        await _service.ImportMembersAsync(request);

        var member = await _context.Members.FirstAsync(m => m.NID == "1990111222");
        member.TShirtSize.Should().Be("L");
        member.FullName.Should().Be("Ayesha Rahman");
    }

    // ---- duplicate handling --------------------------------------------------------

    [Test]
    public async Task Import_RefusesFile_WithDuplicateNid()
    {
        var request = Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile"],
                ["Ayesha Rahman", "1990111222", "ayesha@example.com", "01711000111"],
                ["Ayesha Duplicate", "1990111222", "other@example.com", "01711000222"]),
            StandardMapping());

        var result = await _service.ImportMembersAsync(request);

        result.SuccessCount.Should().Be(0);
        result.FailureCount.Should().Be(1);
        result.Errors.Should().Contain(e => e.Contains("Duplicate NID"));
        (await _context.Members.CountAsync(m => m.NID == "1990111222")).Should().Be(0);
    }

    [Test]
    public async Task ImportMembersAsync_UpdatesExistingMember_WhenNidAlreadyInDatabase()
    {
        var existing = await CreateAndSaveTestMemberAsync("Old Name", "old@example.com", "01700000000", "1990111222");
        DetachAll();

        var request = Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile"],
                ["Updated Name", "1990111222", "updated@example.com", "01711000111"]),
            StandardMapping());

        var result = await _service.ImportMembersAsync(request);

        result.SuccessCount.Should().Be(1);
        (await _context.Members.CountAsync(m => m.NID == "1990111222"))
            .Should().Be(1, "an existing NID must update in place, not insert a second row");

        var member = await _context.Members.AsNoTracking().FirstAsync(m => m.Id == existing.Id);
        member.FullName.Should().Be("Updated Name");
        member.Email.Should().Be("updated@example.com");
    }

    [Test]
    public async Task ImportMembersAsync_DeDuplicatesEmail_WhenItCollidesWithAnotherRow()
    {
        var request = Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile"],
                ["First Person", "1990111222", "shared@example.com", "01711000111"],
                ["Second Person", "1990333444", "shared@example.com", "01711000222"]),
            StandardMapping());

        var result = await _service.ImportMembersAsync(request);

        result.SuccessCount.Should().Be(2);
        var emails = await _context.Members.Select(m => m.Email).ToListAsync();
        emails.Should().OnlyHaveUniqueItems("the unique index on Email must not be violated by an import");
    }

    // ---- 88.1: CSV, membership number collisions, reruns, payments --------------------

    private static IFormFile CsvFile(string content, bool withBom = false)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes(content);
        if (withBom) bytes = System.Text.Encoding.UTF8.GetPreamble().Concat(bytes).ToArray();
        return new FormFile(new MemoryStream(bytes), 0, bytes.Length, "ExcelFile", "members.csv");
    }

    private static Dictionary<string, string> PaymentMapping() => new(StandardMapping())
    {
        ["Amount"] = Constants.MemberImport.PaymentAmountTarget,
        ["PaidOn"] = Constants.MemberImport.PaymentDateTarget,
    };

    private async Task<MemberImportResultDto> ImportTwiceAsync(Func<IFormFile> file, Dictionary<string, string> mapping)
    {
        await _service.ImportMembersAsync(Request(file(), mapping));
        DetachAll();
        var second = await _service.ImportMembersAsync(Request(file(), mapping));
        DetachAll();
        return second;
    }

    [Test]
    [Category("FR-1")]
    public async Task Import_Csv_SameResultAsXlsx()
    {
        string[] headers = ["Name", "NationalId", "Mail", "Mobile"];
        var xlsx = await _service.ImportMembersAsync(Request(
            BuildWorkbook(headers, ["Ayesha Rahman", "1990111222", "ayesha@example.com", "01711000111"]), StandardMapping()));
        var csv = await _service.ImportMembersAsync(Request(
            CsvFile("Name,NationalId,Mail,Mobile\nKarim Uddin,1990333444,karim@example.com,01711000222\n"), StandardMapping()));

        csv.SuccessCount.Should().Be(xlsx.SuccessCount).And.Be(1);
        csv.FailureCount.Should().Be(xlsx.FailureCount);
        var member = await _context.Members.AsNoTracking().FirstAsync(m => m.NID == "1990333444");
        member.FullName.Should().Be("Karim Uddin");
        member.Email.Should().Be("karim@example.com");
        member.MembershipNumber.Should().Be("GHC-1990333444");
    }

    [Test]
    [Category("FR-1")]
    public async Task Import_CsvWithBomAndQuotedCommas_Parses()
    {
        var csv = "Name,NationalId,Mail,Mobile,Address\r\n"
                  + "\"Rahman, Ayesha \"\"Mitu\"\"\",0012345678,ayesha@example.com,01711000111,\"House 4,\r\nRoad 7\"\r\n";

        var mapping = StandardMapping();
        mapping["Address"] = nameof(Member.PresentAddress);
        var result = await _service.ImportMembersAsync(Request(CsvFile(csv, withBom: true), mapping));

        result.SuccessCount.Should().Be(1);
        var member = await _context.Members.AsNoTracking().FirstAsync();
        member.FullName.Should().Be("Rahman, Ayesha \"Mitu\"");
        member.NID.Should().Be("0012345678", "CSV cells stay text so leading zeros survive");
        member.PresentAddress.Should().Be("House 4,\r\nRoad 7");
    }

    [Test]
    public void ReadCsvRecords_HandlesEmptyFieldsAndMissingFinalNewline()
    {
        var records = MemberImportService.ReadCsvRecords(new StringReader("a,,c\n\"\",x")).ToList();

        records.Should().HaveCount(2);
        records[0].Should().Equal("a", "", "c");
        records[1].Should().Equal("", "x");
    }

    [Test]
    [Category("FR-2")]
    public async Task Import_RejectsRow_WhenMembershipNumberBelongsToAnotherMember()
    {
        var holder = await CreateAndSaveTestMemberAsync("Holder", "holder@example.com", "01700000001", "1111111111");
        holder.MembershipNumber = "GHC-2222222222";
        await _context.SaveChangesAsync();
        DetachAll();

        var result = await _service.ImportMembersAsync(Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile"],
                ["Newcomer", "2222222222", "new@example.com", "01711000111"],
                ["Other", "3333333333", "other@example.com", "01711000222"]),
            StandardMapping()));

        result.SuccessCount.Should().Be(0, "one bad row refuses the whole file");
        result.FailureCount.Should().Be(1);
        result.Errors.Should().Contain(e => e.Contains("Row 2") && e.Contains("GHC-2222222222"));
        (await _context.Members.AnyAsync(m => m.NID == "2222222222" || m.NID == "3333333333")).Should().BeFalse();
    }

    [Test]
    [Category("FR-2")]
    public async Task Import_RejectedUpdateRow_LeavesExistingMemberUnchanged()
    {
        var holder = await CreateAndSaveTestMemberAsync("Holder", "holder@example.com", "01700000001", "1111111111");
        holder.MembershipNumber = "TAKEN-1";
        var existing = await CreateAndSaveTestMemberAsync("Old Name", "old@example.com", "01700000002", "2222222222");
        await _context.SaveChangesAsync();
        DetachAll();

        var mapping = StandardMapping();
        mapping["Number"] = nameof(Member.MembershipNumber);
        var result = await _service.ImportMembersAsync(Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile", "Number"],
                ["New Name", "2222222222", "new@example.com", "01711000111", "TAKEN-1"]),
            mapping));

        result.FailureCount.Should().Be(1);
        var member = await _context.Members.AsNoTracking().FirstAsync(m => m.Id == existing.Id);
        member.FullName.Should().Be("Old Name");
        member.Email.Should().Be("old@example.com");
    }

    [Test]
    [Category("FR-2")]
    public async Task Import_RejectsSecondRow_WhenTwoRowsShareAMembershipNumber()
    {
        var mapping = StandardMapping();
        mapping["Number"] = nameof(Member.MembershipNumber);
        var result = await _service.ImportMembersAsync(Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile", "Number"],
                ["First", "1990111222", "first@example.com", "01711000111", "SAME-1"],
                ["Second", "1990333444", "second@example.com", "01711000222", "SAME-1"]),
            mapping));

        result.SuccessCount.Should().Be(0);
        result.Errors.Should().Contain(e => e.Contains("Row 3") && e.Contains("SAME-1"));
    }

    [Test]
    [Category("FR-3")]
    public async Task Rerun_DoesNotDuplicateAcademicRecords()
    {
        var mapping = StandardMapping();
        mapping["Cert"] = "GHCLastCertificate";
        mapping["Year"] = "GHCLastCertificatePassingYear";

        await ImportTwiceAsync(() => BuildWorkbook(["Name", "NationalId", "Mail", "Mobile", "Cert", "Year"],
            ["Ayesha Rahman", "1990111222", "ayesha@example.com", "01711000111", "HSC", "2010"]), mapping);

        var member = await _context.Members.Include(m => m.AcademicHistory).AsNoTracking().FirstAsync();
        member.AcademicHistory.Should().HaveCount(1);
    }

    [Test]
    [Category("FR-3")]
    public async Task Rerun_DoesNotDuplicateProfessionalRecords()
    {
        var mapping = StandardMapping();
        mapping["Job"] = "Designation";
        mapping["Sector"] = "ProfessionalSector";

        await ImportTwiceAsync(() => BuildWorkbook(["Name", "NationalId", "Mail", "Mobile", "Job", "Sector"],
            ["Ayesha Rahman", "1990111222", "ayesha@example.com", "01711000111", "Engineer", "Private"]), mapping);

        var member = await _context.Members.Include(m => m.ProfessionalHistory).AsNoTracking().FirstAsync();
        member.ProfessionalHistory.Should().HaveCount(1);
    }

    [Test]
    [Category("FR-3")]
    public async Task Rerun_DoesNotDuplicateUsersOrRoles()
    {
        _userService.Setup(x => x.CreateUserAccountAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(async (int memberId, string username, string _, CancellationToken ct) =>
            {
                var user = new User { MemberId = memberId, Username = username, PasswordHash = "hash" };
                _context.Users.Add(user);
                await _context.SaveChangesAsync(ct);
                return user;
            });

        await ImportTwiceAsync(() => BuildWorkbook(["Name", "NationalId", "Mail", "Mobile"],
            ["Ayesha Rahman", "1990111222", "ayesha@example.com", "01711000111"]), StandardMapping());

        var memberId = (await _context.Members.AsNoTracking().FirstAsync()).Id;
        var users = await _context.Users.Include(u => u.Roles).AsNoTracking().Where(u => u.MemberId == memberId).ToListAsync();
        users.Should().ContainSingle();
        users[0].Roles.Count(r => r.Name == Constants.Roles.Member).Should().Be(1);
        _userService.Verify(x => x.CreateUserAccountAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    [Category("FR-3")]
    public async Task Rerun_DoesNotDuplicatePaymentHistory()
    {
        await ImportTwiceAsync(() => BuildWorkbook(["Name", "NationalId", "Mail", "Mobile", "Amount", "PaidOn"],
            ["Ayesha Rahman", "1990111222", "ayesha@example.com", "01711000111", "500", "15-12-2026"]), PaymentMapping());

        var payments = await _context.PaymentHistories.AsNoTracking().ToListAsync();
        payments.Should().ContainSingle();
        payments[0].TransactionId.Should().Be("IMPORT-1990111222-20261215");
    }

    [Test]
    [Category("FR-3")]
    public async Task Rerun_WithTransactionId_DoesNotDuplicatePaymentHistory()
    {
        var mapping = PaymentMapping();
        mapping["Tx"] = Constants.MemberImport.PaymentTransactionIdTarget;

        var second = await ImportTwiceAsync(() => BuildWorkbook(["Name", "NationalId", "Mail", "Mobile", "Amount", "PaidOn", "Tx"],
            ["Ayesha Rahman", "1990111222", "ayesha@example.com", "01711000111", "500", "2026-12-15", "BK-778"]), mapping);

        (await _context.PaymentHistories.CountAsync(p => p.TransactionId == "BK-778")).Should().Be(1);
        second.Errors.Should().NotContain(e => e.Contains("BK-778"), "the same member rerunning its own transaction is not an error");
        second.Tables.Single(t => t.Table == "PaymentHistories").Skipped.Should().Be(1);
    }

    [Test]
    [Category("FR-3")]
    public async Task Import_Payment_IsPendingManualReceiptForAdminToVerify()
    {
        var result = await _service.ImportMembersAsync(Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile", "Amount", "PaidOn"],
                ["Ayesha Rahman", "1990111222", "ayesha@example.com", "01711000111", "1500.50", "15-12-2026"]),
            PaymentMapping()));

        result.SuccessCount.Should().Be(1);
        var payment = await _context.PaymentHistories.AsNoTracking().SingleAsync();
        payment.Status.Should().Be(Enums.PaymentStatus.Pending);
        payment.PaymentMethod.Should().Be(Enums.PaymentMethod.ManualReceipt);
        payment.FinancialCategory.Should().Be(Enums.FinancialCategory.MembershipFee);
        payment.Notes.Should().Be(Constants.MemberImport.ImportedPaymentNote);
        payment.Amount.Should().Be(1500.50m);
        payment.PaidAt.Date.Should().Be(new DateTime(2026, 12, 15));
    }

    [Test]
    [Category("FR-3")]
    public async Task Import_Payment_WithBadAmountOrNoDate_RefusesFile()
    {
        var result = await _service.ImportMembersAsync(Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile", "Amount", "PaidOn"],
                ["Ayesha Rahman", "1990111222", "ayesha@example.com", "01711000111", "abc", "15-12-2026"],
                ["Karim Uddin", "1990333444", "karim@example.com", "01711000222", "500", ""]),
            PaymentMapping()));

        result.SuccessCount.Should().Be(0);
        (await _context.Members.CountAsync()).Should().Be(0);
        result.Errors.Should().Contain(e => e.Contains("Row 2") && e.Contains("not a positive number"));
        result.Errors.Should().Contain(e => e.Contains("Row 3") && e.Contains("neither a transaction ID nor a date"));
        (await _context.PaymentHistories.CountAsync()).Should().Be(0);
    }

    [Test]
    [Category("FR-3")]
    public async Task Import_Payment_WithTransactionIdOfAnotherMember_RefusesFile()
    {
        var other = await CreateAndSaveTestMemberAsync("Other", "other@example.com", "01700000001", "9999999999");
        _context.PaymentHistories.Add(new PaymentHistory { MemberId = other.Id, TransactionId = "BK-1", Amount = 100, PaidAt = DateTime.UtcNow });
        await _context.SaveChangesAsync();
        DetachAll();

        var mapping = PaymentMapping();
        mapping["Tx"] = Constants.MemberImport.PaymentTransactionIdTarget;
        var result = await _service.ImportMembersAsync(Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile", "Amount", "PaidOn", "Tx"],
                ["Ayesha Rahman", "1990111222", "ayesha@example.com", "01711000111", "500", "15-12-2026", "BK-1"]),
            mapping));

        result.SuccessCount.Should().Be(0);
        result.Errors.Should().Contain(e => e.Contains("BK-1") && e.Contains("another payment"));
        result.CellErrors.Should().ContainSingle().Which.ColumnKey.Should().Be("Tx");
        (await _context.PaymentHistories.CountAsync()).Should().Be(1);
    }

    [Test]
    [Category("FR-2")]
    public async Task Import_TwoRowsForOneExistingMember_RefusesFile()
    {
        var existing = await CreateAndSaveTestMemberAsync("Old Name", "old@example.com", "01700000000", "1990111222");
        DetachAll();

        var result = await _service.ImportMembersAsync(Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile"],
                ["First Edit", "1990111222", "first@example.com", "01711000111"],
                ["Second Edit", "1990111222", "second@example.com", "01711000222"]),
            StandardMapping()));

        result.SuccessCount.Should().Be(0);
        result.Errors.Should().Contain(e => e.Contains("Row 3") && e.Contains("Duplicate NID"));
        var member = await _context.Members.AsNoTracking().FirstAsync(m => m.Id == existing.Id);
        member.FullName.Should().Be("Old Name");
        member.Email.Should().Be("old@example.com");
    }

    [Test]
    [Category("FR-2")]
    public async Task Import_RejectedUpdateRow_AddsNoHistoryRecords()
    {
        var holder = await CreateAndSaveTestMemberAsync("Holder", "holder@example.com", "01700000001", "1111111111");
        holder.MembershipNumber = "TAKEN-1";
        var existing = await CreateAndSaveTestMemberAsync("Old Name", "old@example.com", "01700000002", "2222222222");
        await _context.SaveChangesAsync();
        DetachAll();

        var mapping = StandardMapping();
        mapping["Number"] = nameof(Member.MembershipNumber);
        mapping["Job"] = "Designation";
        mapping["Cert"] = "HighestCertificate";
        var result = await _service.ImportMembersAsync(Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile", "Number", "Job", "Cert"],
                ["New Name", "2222222222", "new@example.com", "01711000111", "TAKEN-1", "Engineer", "MSc"]),
            mapping));

        result.FailureCount.Should().Be(1);
        var member = await _context.Members.Include(m => m.ProfessionalHistory).Include(m => m.AcademicHistory)
            .AsNoTracking().FirstAsync(m => m.Id == existing.Id);
        member.ProfessionalHistory.Should().BeEmpty();
        member.AcademicHistory.Should().ContainSingle("only the record the member already had stays");
        member.FullName.Should().Be("Old Name");
    }

    [Test]
    [Category("FR-2")]
    public async Task Import_UpdateRowWithBlankName_KeepsExistingName()
    {
        var existing = await CreateAndSaveTestMemberAsync("Old Name", "old@example.com", "01700000000", "1990111222");
        DetachAll();

        var result = await _service.ImportMembersAsync(Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile"],
                ["", "1990111222", "changed@example.com", "01711000111"],
                ["Other", "1990333444", "other@example.com", "01711000222"]),
            StandardMapping()));

        result.SuccessCount.Should().Be(2, "a blank cell on an update row keeps the stored value");
        var member = await _context.Members.AsNoTracking().FirstAsync(m => m.Id == existing.Id);
        member.FullName.Should().Be("Old Name");
        member.Email.Should().Be("changed@example.com");
    }

    [Test]
    public void ReadCsvRecords_TreatsLoneCrAsLineBreakAndKeepsMidFieldQuote()
    {
        var records = MemberImportService.ReadCsvRecords(new StringReader("a,b\rc 5\" tall,d\r\n")).ToList();

        records.Should().HaveCount(2);
        records[0].Should().Equal("a", "b");
        records[1].Should().Equal("c 5\" tall", "d");
    }

    [Test]
    [Category("FR-3")]
    public async Task Import_Payment_ReadsSlashDateAsDayFirst()
    {
        await _service.ImportMembersAsync(Request(
            BuildWorkbook(["Name", "NationalId", "Mail", "Mobile", "Amount", "PaidOn"],
                ["Ayesha Rahman", "1990111222", "ayesha@example.com", "01711000111", "500", "03/04/2026"]),
            PaymentMapping()));

        var payment = await _context.PaymentHistories.AsNoTracking().SingleAsync();
        payment.PaidAt.Date.Should().Be(new DateTime(2026, 4, 3));
    }

    // ---- spec 008 FR-4 and FR-5: one transaction, counts per table -----------------

    private void UsersCreatedForReal()
    {
        _userService.Setup(x => x.CreateUserAccountAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(async (int memberId, string username, string _, CancellationToken ct) =>
            {
                var user = new User { MemberId = memberId, Username = username, PasswordHash = "hash" };
                _context.Users.Add(user);
                await _context.SaveChangesAsync(ct);
                return user;
            });
    }

    private static Dictionary<string, string> FullMapping() => new(PaymentMapping())
    {
        ["Cert"] = "GHCLastCertificate",
        ["Year"] = "GHCLastCertificatePassingYear",
        ["Job"] = "Designation",
    };

    private static IFormFile FullWorkbook() => BuildWorkbook(
        ["Name", "NationalId", "Mail", "Mobile", "Amount", "PaidOn", "Cert", "Year", "Job"],
        ["Ayesha Rahman", "1990111222", "ayesha@example.com", "01711000111", "500", "15-12-2026", "HSC", "2010", "Engineer"],
        ["Karim Uddin", "1990333444", "karim@example.com", "01711000222", "700", "14-12-2026", "HSC", "2011", "Doctor"]);

    private async Task<Dictionary<string, int>> RowCountsAsync() => new()
    {
        ["Members"] = await _context.Members.IgnoreQueryFilters().CountAsync(),
        ["AcademicRecords"] = await _context.AcademicRecords.CountAsync(),
        ["ProfessionalRecords"] = await _context.ProfessionalRecords.CountAsync(),
        ["PaymentHistories"] = await _context.PaymentHistories.IgnoreQueryFilters().CountAsync(),
        ["Users"] = await _context.Users.CountAsync(),
        ["UserRoles"] = await _context.Users.SelectMany(u => u.Roles).CountAsync(),
    };

    [Test]
    [Category("FR-4")]
    [Category("FR-5")]
    public async Task ImportTwice_SecondRunInsertsNothing_AndRowCountsMatch()
    {
        UsersCreatedForReal();
        var before = await RowCountsAsync();

        await _service.ImportMembersAsync(Request(FullWorkbook(), FullMapping()));
        DetachAll();
        var afterFirst = await RowCountsAsync();
        var second = await _service.ImportMembersAsync(Request(FullWorkbook(), FullMapping()));
        DetachAll();
        var afterSecond = await RowCountsAsync();

        afterFirst["Members"].Should().Be(before["Members"] + 2);
        afterFirst.Keys.Should().OnlyContain(table => afterFirst[table] > before[table], "the first run adds a row to every table");
        afterSecond.Should().Equal(afterFirst);
        second.Tables.Select(t => t.Table).Should().BeEquivalentTo(afterFirst.Keys);
        second.Tables.Should().OnlyContain(t => t.Inserted == 0);
        second.Tables.Single(t => t.Table == "Members").Updated.Should().Be(2);
        second.Tables.Single(t => t.Table == "PaymentHistories").Skipped.Should().Be(2);
        second.Tables.Single(t => t.Table == "UserRoles").Skipped.Should().Be(2);
    }

    [Test]
    [Category("FR-5")]
    public async Task Result_ReportsCountsPerTable()
    {
        UsersCreatedForReal();
        await CreateAndSaveTestMemberAsync("Old Name", "old@example.com", "01711000111", "1990111222");
        DetachAll();

        var result = await _service.ImportMembersAsync(Request(BuildWorkbook(
            ["Name", "NationalId", "Mail", "Mobile", "Amount", "PaidOn", "Cert", "Year", "Job"],
            ["Ayesha Rahman", "1990111222", "old@example.com", "01711000111", "500", "15-12-2026", "HSC", "2010", "Engineer"],
            ["Karim Uddin", "1990333444", "karim@example.com", "01711000222", "700", "14-12-2026", "HSC", "2011", "Doctor"]), FullMapping()));

        var tables = result.Tables.ToDictionary(t => t.Table);
        tables.Should().HaveCount(6);
        tables["Members"].Should().BeEquivalentTo(new { Inserted = 1, Updated = 1, Skipped = 0 });
        tables["ProfessionalRecords"].Inserted.Should().Be(2);
        tables["PaymentHistories"].Should().BeEquivalentTo(new { Inserted = 2, Updated = 0, Skipped = 0 });
        tables["Users"].Should().BeEquivalentTo(new { Inserted = 2, Updated = 0, Skipped = 0 });
        tables["UserRoles"].Inserted.Should().Be(2);
    }

    [Test]
    [Category("FR-4")]
    [Category("NFR-R5")]
    public async Task FailureMidBatch_LeavesNoRows()
    {
        // The second account write breaks the unique username index, a real database failure.
        _userService.Setup(x => x.CreateUserAccountAsync(It.IsAny<int>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns(async (int memberId, string _, string _, CancellationToken ct) =>
            {
                var user = new User { MemberId = memberId, Username = "same-name", PasswordHash = "hash" };
                _context.Users.Add(user);
                await _context.SaveChangesAsync(ct);
                return user;
            });
        _storage.Setup(x => x.SaveFileAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<Enums.FileUploadType>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("uploads/photo-1.jpg");
        var before = await RowCountsAsync();

        var request = Request(FullWorkbook(), FullMapping());
        var photoBytes = new MemoryStream([1, 2, 3]);
        request.Photos.Add(new FormFile(photoBytes, 0, photoBytes.Length, "Photos", "1990111222.jpg"));
        var result = await _service.ImportMembersAsync(request);

        DetachAll();
        (await RowCountsAsync()).Should().Equal(before);
        result.SuccessCount.Should().Be(0);
        result.Tables.Should().OnlyContain(t => t.Inserted == 0 && t.Updated == 0);
        result.Errors.Should().Contain(e => e.Contains("Row 3") && e.Contains("Nothing was saved"));
        _storage.Verify(x => x.SaveFileAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<Enums.FileUploadType>(), It.IsAny<CancellationToken>()),
            Times.Never, "photos are stored only after the commit");
    }

    [Test]
    [Category("FR-4")]
    public async Task UsernameHeldByAnotherAccount_RefusesFile()
    {
        UsersCreatedForReal();
        _context.Users.Add(new User { Username = "1990333444", PasswordHash = "hash", MemberId = null });
        await _context.SaveChangesAsync();
        DetachAll();

        var result = await _service.ImportMembersAsync(Request(FullWorkbook(), FullMapping()));

        result.SuccessCount.Should().Be(0);
        result.FailureCount.Should().Be(1);
        result.Errors.Should().Contain(e => e.Contains("Row 3") && e.Contains("belongs to another account"));
        result.Tables.Single(t => t.Table == "Members").Should().BeEquivalentTo(new { Inserted = 0, Updated = 0, Skipped = 1 });
        (await _context.Members.AsNoTracking().Select(m => m.NID).ToListAsync()).Should().BeEmpty();
    }

    [Test]
    [Category("FR-4")]
    public async Task Photo_IsStoredAfterTheCommit()
    {
        UsersCreatedForReal();
        _storage.Setup(x => x.SaveFileAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<int>(), It.IsAny<Enums.FileUploadType>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("uploads/photo-1.jpg");

        var request = Request(FullWorkbook(), FullMapping());
        var photoBytes = new MemoryStream([1, 2, 3]);
        request.Photos.Add(new FormFile(photoBytes, 0, photoBytes.Length, "Photos", "1990111222.jpg"));
        var result = await _service.ImportMembersAsync(request);

        result.SuccessCount.Should().Be(2);
        var member = await _context.Members.AsNoTracking().SingleAsync(m => m.NID == "1990111222");
        member.PhotoPath.Should().Be("uploads/photo-1.jpg");
    }

    // ---- export --------------------------------------------------------------------

    [Test]
    public async Task ExportMembersToExcelAsync_ProducesAReadableWorkbook()
    {
        await CreateAndSaveTestMemberAsync("Exported Member", "export@example.com", "01712345000", "5550001111");

        var bytes = await _service.ExportMembersToExcelAsync();

        bytes.Should().NotBeNullOrEmpty();
        using var wb = new XLWorkbook(new MemoryStream(bytes));
        var ws = wb.Worksheets.First();
        ws.RangeUsed()!.RowsUsed().Count().Should().BeGreaterThan(1, "a header row plus at least one member");
    }

    [Test, Category("FR-1")]
    public async Task Preview_WritesNothing()
    {
        var existing = await CreateAndSaveTestMemberAsync();
        var originalName = existing.FullName;
        var before = await RowCountsAsync();
        var file = BuildWorkbook(
            new[] { "Name", "NationalId", "Mail", "Mobile", "Amount", "PaidOn" },
            new[] { "Changed Name", existing.NID, existing.Email, existing.MobileNo, "500", "05-01-2026" },
            new[] { "New Person", "9911", "new9911@example.com", "01700009911", "500", "05-01-2026" });

        var preview = await _service.PreviewAsync(Request(file, PaymentMapping()));

        DetachAll();
        preview.Rows.Should().HaveCount(2);
        (await RowCountsAsync()).Should().BeEquivalentTo(before);
        (await _context.Members.FindAsync(existing.Id))!.FullName.Should().Be(originalName);
        _context.ChangeTracker.Entries().Should().NotContain(e => e.State != EntityState.Unchanged);
    }

    [Test, Category("FR-1")]
    public async Task Preview_CellError_CarriesRowAndColumn()
    {
        var file = BuildWorkbook(
            new[] { "Name", "NationalId", "Mail", "Mobile", "Amount", "PaidOn" },
            new[] { "Good Person", "9921", "g9921@example.com", "01700009921", "500", "05-01-2026" },
            new[] { "", "9922", "g9922@example.com", "01700009922", "abc", "05-01-2026" });

        var preview = await _service.PreviewAsync(Request(file, PaymentMapping()));

        preview.CanCommit.Should().BeFalse();
        preview.Errors.Should().ContainSingle().Which.Should().BeEquivalentTo(new { RowIndex = 2, ColumnKey = "Name" });
        preview.Columns.Select(c => c.Key).Should().Equal("Name", "NationalId", "Mail", "Mobile", "Amount", "PaidOn");
        preview.Rows[1].Cells[4].Should().Be("abc");
    }

    [Test, Category("FR-1")]
    public async Task Preview_ValidFile_CanCommit()
    {
        var file = BuildWorkbook(
            new[] { "Name", "NationalId", "Mail", "Mobile" },
            new[] { "Good Person", "9931", "g9931@example.com", "01700009931" });

        var preview = await _service.PreviewAsync(Request(file, StandardMapping()));

        preview.CanCommit.Should().BeTrue();
        preview.Errors.Should().BeEmpty();
    }

    [Test, Category("FR-4")]
    public async Task Import_FileWithErrors_IsRefused()
    {
        var before = await RowCountsAsync();
        var file = BuildWorkbook(
            new[] { "Name", "NationalId", "Mail", "Mobile", "Amount", "PaidOn" },
            new[] { "Good Person", "9941", "g9941@example.com", "01700009941", "500", "05-01-2026" },
            new[] { "Other Person", "9942", "g9942@example.com", "01700009942", "abc", "05-01-2026" });

        var result = await _service.ImportMembersAsync(Request(file, PaymentMapping()));

        result.SuccessCount.Should().Be(0);
        result.CellErrors.Should().ContainSingle().Which.Should().BeEquivalentTo(new { RowIndex = 2, ColumnKey = "Amount" });
        DetachAll();
        (await RowCountsAsync()).Should().BeEquivalentTo(before);
    }
}
