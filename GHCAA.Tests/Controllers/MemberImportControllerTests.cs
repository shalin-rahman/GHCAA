using GHCAA.API.Controllers;
using GHCAA.Application.DTOs;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace GHCAA.Tests.Controllers
{
    [TestFixture]
    public class MemberImportControllerTests
    {
        private Mock<IMemberImportService> _importServiceMock;
        private Mock<IFileValidationService> _fileValidationServiceMock;
        private MemberImportController _controller;

        [SetUp]
        public void Setup()
        {
            _importServiceMock = new Mock<IMemberImportService>();
            _fileValidationServiceMock = new Mock<IFileValidationService>();
            _fileValidationServiceMock.Setup(x => x.Validate(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<long>(), It.IsAny<FileCategory>(), It.IsAny<long>()))
                                      .Returns(new FileValidationResult { IsValid = true });
            _controller = new MemberImportController(_importServiceMock.Object, _fileValidationServiceMock.Object);
        }

        private static IFormFile CreateFormFile(string fileName, string contentType)
        {
            var ms = new MemoryStream(new byte[] { 1, 2, 3 });
            return new FormFile(ms, 0, ms.Length, "ExcelFile", fileName) { Headers = new HeaderDictionary(), ContentType = contentType };
        }

        [Test]
        public async Task Import_ReturnsOk()
        {
            var request = new MemberImportRequestDto { ExcelFile = CreateFormFile("members.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet") };
            var resultDto = new MemberImportResultDto { SuccessCount = 10, FailureCount = 0 };

            _importServiceMock.Setup(x => x.ImportMembersAsync(request, It.IsAny<CancellationToken>()))
                              .ReturnsAsync(resultDto);

            var result = await _controller.Import(request, CancellationToken.None);

            Assert.That(result, Is.InstanceOf<OkObjectResult>());
            var okResult = result as OkObjectResult;
            Assert.That(okResult!.Value, Is.EqualTo(resultDto));
        }

        // 48.12: a renamed executable/script uploaded as "members.xlsx" must not reach
        // MemberImportService.OpenReadStream() - the same content-validation gate that
        // FinancialsController already applies to receipts.
        [Category("Security")]
        [Test]
        public async Task Import_WhenExcelFileFailsValidation_ReturnsBadRequestAndDoesNotImport()
        {
            _fileValidationServiceMock.Setup(x => x.Validate(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<long>(), It.IsAny<FileCategory>(), It.IsAny<long>()))
                                      .Returns(FileValidationResult.Fail("File content does not match its declared type."));

            var request = new MemberImportRequestDto { ExcelFile = CreateFormFile("members.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet") };

            var result = await _controller.Import(request, CancellationToken.None);

            Assert.That(result, Is.InstanceOf<ObjectResult>());
            var problemResult = result as ObjectResult;
            Assert.That(problemResult!.StatusCode, Is.EqualTo(StatusCodes.Status400BadRequest));
            _importServiceMock.Verify(x => x.ImportMembersAsync(It.IsAny<MemberImportRequestDto>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Category("FR-1")]
        [Test]
        public async Task Import_UnknownExtension_Returns400()
        {
            var request = new MemberImportRequestDto { ExcelFile = CreateFormFile("members.xls", "application/vnd.ms-excel") };

            var result = await _controller.Import(request, CancellationToken.None);

            Assert.That((result as ObjectResult)!.StatusCode, Is.EqualTo(StatusCodes.Status400BadRequest));
            _importServiceMock.Verify(x => x.ImportMembersAsync(It.IsAny<MemberImportRequestDto>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Test]
        public async Task Import_EmptyFile_Returns400NoFileUploaded()
        {
            var file = new FormFile(new MemoryStream(), 0, 0, "ExcelFile", "members.csv");
            var request = new MemberImportRequestDto { ExcelFile = file };

            var result = await _controller.Import(request, CancellationToken.None);

            var problem = (result as ObjectResult)!;
            Assert.That(problem.StatusCode, Is.EqualTo(StatusCodes.Status400BadRequest));
            Assert.That((problem.Value as ProblemDetails)!.Detail, Does.Contain("No file uploaded"));
        }

        [Category("FR-1")]
        [Test]
        public async Task Import_Csv_SkipsSpreadsheetSignatureCheckAndImports()
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes("Name,NationalId\nAyesha,1990111222\n");
            var file = new FormFile(new MemoryStream(bytes), 0, bytes.Length, "ExcelFile", "members.csv");
            var request = new MemberImportRequestDto { ExcelFile = file };
            _importServiceMock.Setup(x => x.ImportMembersAsync(request, It.IsAny<CancellationToken>()))
                              .ReturnsAsync(new MemberImportResultDto { SuccessCount = 1 });

            var result = await _controller.Import(request, CancellationToken.None);

            Assert.That(result, Is.InstanceOf<OkObjectResult>());
            _fileValidationServiceMock.Verify(x => x.Validate(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<string?>(), It.IsAny<long>(), It.IsAny<FileCategory>(), It.IsAny<long>()), Times.Never);
        }

        [Category("Security")]
        [Test]
        public async Task Import_CsvWithNulBytes_Returns400()
        {
            var bytes = new byte[] { 0x4D, 0x5A, 0x00, 0x01 };
            var request = new MemberImportRequestDto { ExcelFile = new FormFile(new MemoryStream(bytes), 0, bytes.Length, "ExcelFile", "members.csv") };

            var result = await _controller.Import(request, CancellationToken.None);

            Assert.That((result as ObjectResult)!.StatusCode, Is.EqualTo(StatusCodes.Status400BadRequest));
            _importServiceMock.Verify(x => x.ImportMembersAsync(It.IsAny<MemberImportRequestDto>(), It.IsAny<CancellationToken>()), Times.Never);
        }

        [Category("Security")]
        [Test]
        public void Preview_UsesImportPolicy()
        {
            var policy = typeof(MemberImportController).GetCustomAttributes(typeof(AuthorizeAttribute), true).Cast<AuthorizeAttribute>().Single().Policy;
            var preview = typeof(MemberImportController).GetMethod(nameof(MemberImportController.Preview))!;

            Assert.That(policy, Is.EqualTo(Constants.Policies.AdminOnly));
            Assert.That(preview.GetCustomAttributes(typeof(AllowAnonymousAttribute), true), Is.Empty);
            Assert.That(preview.GetCustomAttributes(typeof(AuthorizeAttribute), true), Is.Empty);
        }

        [Category("FR-4")]
        [Test]
        public async Task Import_WhenTheServiceReportsCellErrors_Returns400()
        {
            var request = new MemberImportRequestDto { ExcelFile = CreateFormFile("members.xlsx", "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet") };
            var refused = new MemberImportResultDto { CellErrors = { new MemberImportCellErrorDto { RowIndex = 1, ColumnKey = "Name", Message = "Missing Full Name." } } };
            _importServiceMock.Setup(x => x.ImportMembersAsync(request, It.IsAny<CancellationToken>())).ReturnsAsync(refused);

            var result = await _controller.Import(request, CancellationToken.None);

            Assert.That(result, Is.InstanceOf<BadRequestObjectResult>());
        }
    }
}
