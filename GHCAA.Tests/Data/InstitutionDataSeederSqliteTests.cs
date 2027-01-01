using System.Text.Json;
using FluentAssertions;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace GHCAA.Tests.Data
{
    // The end-to-end suite boots the API on SQLite with the Visual profile. If the seeder stops after
    // the first table there, no account exists and every login in the suite fails.
    [TestFixture]
    public class InstitutionDataSeederSqliteTests
    {
        private SqliteConnection _connection = null!;
        private ApplicationDbContext _context = null!;
        private string _directory = null!;

        [SetUp]
        public async Task SetUp()
        {
            _directory = Directory.CreateTempSubdirectory("institution-seed-").FullName;
            _connection = new SqliteConnection("Data Source=:memory:");
            await _connection.OpenAsync();
            _context = new ApplicationDbContext(
                new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options);
            await _context.Database.EnsureCreatedAsync();
        }

        [TearDown]
        public async Task TearDown()
        {
            await _context.DisposeAsync();
            await _connection.DisposeAsync();
            Directory.Delete(_directory, recursive: true);
        }

        private Task WriteSeedAsync<T>(string fileName, T row) =>
            File.WriteAllTextAsync(Path.Combine(_directory, fileName), JsonSerializer.Serialize(new[] { row }));

        [Test]
        public async Task SeedsTheTablesAfterTheFirstOne()
        {
            await WriteSeedAsync("members.json", new Member
            {
                Id = 7001,
                FullName = "Seed Member",
                Email = "seed@example.org",
                MobileNo = "01700000001",
                NID = "7001700170",
                FatherName = "Father",
                MotherName = "Mother",
                DateOfBirth = new DateTime(1990, 1, 1),
                Gender = Enums.Gender.Male,
                BloodGroup = Enums.BloodGroup.APositive,
                PresentAddress = "Present",
                PermanentAddress = "Permanent",
                EmergencyContactName = "Contact",
                EmergencyContactRelation = "Relation",
                EmergencyContactPhone = "01800000001",
                Status = Enums.MembershipStatus.Active,
                AppliedDate = DateTime.UtcNow
            });
            await WriteSeedAsync("users.json", new User { Id = 7001, Username = "seed-user", PasswordHash = "x", MemberId = 7001, CreatedAt = DateTime.UtcNow });

            foreach (var entry in InstitutionDataSeeder.Registry.Take(2))
                await entry.SeedAsync(_context, _directory, NullLogger.Instance, CancellationToken.None);

            (await _context.Set<Member>().IgnoreQueryFilters().AnyAsync(m => m.Id == 7001)).Should().BeTrue();
            (await _context.Set<User>().IgnoreQueryFilters().AnyAsync(u => u.Username == "seed-user")).Should().BeTrue();
        }
    }
}
