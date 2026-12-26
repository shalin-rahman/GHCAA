using System.Text.Json;
using FluentAssertions;
using NUnit.Framework;

namespace GHCAA.Tests.OrgConfig
{
    [TestFixture]
    public class GhcPackContentTests
    {
        private static readonly string Root = AppContext.BaseDirectory;
        private static readonly string Pack = Path.Combine(Root, "profiles", "ghc");

        [TestCase("site-content.json", "site_content.json")]
        [TestCase("email-templates.json", "email_templates.json")]
        [TestCase("lookups.json", "lookups.json")]
        public void CopiedFiles_MatchTheSeed(string packFile, string seedFile)
        {
            File.ReadAllBytes(Path.Combine(Pack, packFile)).Should()
                .Equal(File.ReadAllBytes(Path.Combine(Root, "Data", "Seed", seedFile)));
        }

        [Test]
        public void EveryDefaultFile_HasAGhcOne()
        {
            var defaults = Path.Combine(Root, "profiles", "default");
            var missing = Directory.EnumerateFiles(defaults, "*", SearchOption.AllDirectories)
                .Select(f => Path.GetRelativePath(defaults, f))
                .Where(f => !f.StartsWith("demo-data"))
                .Where(f => !File.Exists(Path.Combine(Pack, f)));

            missing.Should().BeEmpty("a missing file silently falls back to the sample pack");
        }

        // Real member records stay out of the pack until TODO 62.31 is decided.
        [Test]
        public void Pack_HasNoDemoData()
        {
            Directory.Exists(Path.Combine(Pack, "demo-data")).Should().BeFalse();
        }

        [Test]
        public void Documents_Exist()
        {
            using var documents = JsonDocument.Parse(File.ReadAllText(Path.Combine(Pack, "documents.json")));

            foreach (var document in documents.RootElement.EnumerateArray())
            {
                File.Exists(Path.Combine(Pack, document.GetProperty("file").GetString()!)).Should().BeTrue();
            }
        }
    }
}
