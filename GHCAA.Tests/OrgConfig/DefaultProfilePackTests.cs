using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using GHCAA.Domain;
using GHCAA.Domain.Models;
using NUnit.Framework;

namespace GHCAA.Tests.OrgConfig
{
    [TestFixture]
    public class DefaultProfilePackTests
    {
        private static readonly string Pack = Path.Combine(AppContext.BaseDirectory, "profiles", "default");

        private static string Read(string file) => File.ReadAllText(Path.Combine(Pack, file));

        private static JsonElement Json(string file) => JsonDocument.Parse(Read(file)).RootElement;

        // Same serializer defaults as ApplicationDbContext.LoadSeed, so names are case sensitive.
        private static List<T> Rows<T>(string file) => JsonSerializer.Deserialize<List<T>>(Read(file))!;

        [Test]
        public void TextFiles_CarryNoRealInstitution()
        {
            var files = Directory.EnumerateFiles(Pack, "*", SearchOption.AllDirectories)
                .Where(f => Path.GetExtension(f) != ".png")
                .ToList();

            files.Should().NotBeEmpty();
            foreach (var file in files)
            {
                File.ReadAllText(file).Should().NotContainAny(
                    new[] { "GHC", "Haraganga", "Munshiganj", "1938", "ghcaa-ryl6" }, file);
            }
        }

        [Test]
        public void SeedShapedFiles_FitTheirModels()
        {
            Rows<SiteContent>("site-content.json").Select(c => c.Key).Should().BeEquivalentTo(
                "about-origin", "about-college-today", "about-association", "about-objectives", "contact-intro");
            Rows<LookupItem>("lookups.json").Should().OnlyHaveUniqueItems(l => l.Id)
                .And.OnlyContain(l => l.LookupGroup != null && l.Value != null && l.Label != null);
            Rows<Member>("demo-data/members.json").Should().OnlyContain(m =>
                m.FullName != null && m.Email.EndsWith("@example.org"));
            Rows<AlumniEvent>("demo-data/events.json").Should().NotBeEmpty();
            Rows<EventGallery>("demo-data/galleries.json").Should().NotBeEmpty();

            foreach (var photo in Rows<EventPhoto>("demo-data/photos.json"))
            {
                File.Exists(Path.Combine(Pack, photo.PhotoPath)).Should().BeTrue(photo.PhotoPath);
            }
        }

        [Test]
        public void EmailTemplates_UseOnlyDeclaredPlaceholders()
        {
            var templates = Rows<EmailTemplate>("email-templates.json");

            templates.Select(t => t.Code).Should().BeEquivalentTo(
                "OTP_EMAIL", "WELCOME_EMAIL", "PASSWORD_RESET", "APPLICATION_REJECTED", "PAYMENT_RECEIVED",
                "PAYMENT_STATUS_UPDATED", "FAMILY_LINK_REQUEST", "FAMILY_LINK_ACCEPTED");

            foreach (var template in templates)
            {
                var allowed = Regex.Matches(template.Variables!, @"\w+").Select(m => m.Value)
                    .Concat(new[] { "OrgName", "OrgShortName", "SupportEmail" });
                var used = Regex.Matches(template.Subject + template.Body, @"\{\{(\w+)\}\}")
                    .Select(m => m.Groups[1].Value).Distinct();

                used.Should().BeSubsetOf(allowed, template.Code);
            }
        }

        [Test]
        public void TiersAndGovernance_MatchTheEnumsAndOrgConfigLabels()
        {
            var locales = Json("org-config.json").GetProperty("localization").GetProperty("locales");

            void Check(JsonElement rows, string labelTable, IEnumerable<string> keys)
            {
                rows.EnumerateArray().Select(r => r.GetProperty("key").GetString()).Should().BeEquivalentTo(keys);
                foreach (var row in rows.EnumerateArray())
                {
                    var key = row.GetProperty("key").GetString()!;
                    foreach (var lang in new[] { "en", "bn" })
                    {
                        row.GetProperty("labels").GetProperty(lang).GetString().Should()
                            .Be(locales.GetProperty(lang).GetProperty(labelTable).GetProperty(key).GetString());
                    }
                }
            }

            Check(Json("membership-tiers.json").GetProperty("tiers"), "membershipTypeLabels",
                Enum.GetNames<Enums.MembershipType>());
            Check(Json("governance.json").GetProperty("positions"), "ecRoleLabels",
                Enum.GetNames<Enums.ECPosition>().Where(p => p != nameof(Enums.ECPosition.None)));
        }

        [Test]
        public void ReferencedFiles_Exist()
        {
            var files = Json("documents.json").EnumerateArray()
                .Select(d => d.GetProperty("file").GetString()!)
                .Concat(new[] { "logo", "seal", "app-icon", "splash", "favicon-16", "favicon-32", "favicon-48", "favicon-180" }
                    .Select(a => $"assets/{a}.png"));

            foreach (var file in files)
            {
                File.Exists(Path.Combine(Pack, file)).Should().BeTrue(file);
            }

            Json("seo.json").GetProperty("canonicalBase").GetString().Should().Be("https://example.org/");
        }
    }
}
