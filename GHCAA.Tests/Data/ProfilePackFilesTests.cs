using FluentAssertions;
using GHCAA.Domain.Models;
using GHCAA.Infrastructure.Data;
using System.Collections;
using System.Reflection;
using System.Text.RegularExpressions;

namespace GHCAA.Tests.Data
{
    // A pack without one of these files falls back to another pack or to the shared seed, and the
    // institution then shows someone else's text.
    [TestFixture]
    [NonParallelizable]
    public class ProfilePackFilesTests
    {
        private static readonly (string File, Type EntityType)[] PackFiles =
        {
            ("email_templates.json", typeof(EmailTemplate)),
            ("themes.json", typeof(SpecialDayTheme)),
            ("site_content.json", typeof(SiteContent)),
            ("constitution.json", typeof(Constitution)),
        };

        private static readonly string[] Profiles = { "default", "ghc" };

        private static IEnumerable<TestCaseData> Cases() =>
            from profile in Profiles
            from file in PackFiles
            select new TestCaseData(profile, file.File, file.EntityType).SetArgDisplayNames(profile, file.File);

        private static string RepoRoot()
        {
            var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "profiles")))
                dir = dir.Parent;
            return dir?.FullName ?? throw new DirectoryNotFoundException("No profiles folder above the test output.");
        }

        private static string PackPath(string profile, string file) => Path.Combine(RepoRoot(), "profiles", profile, file);

        [TestCaseSource(nameof(Cases))]
        public void EveryProfile_HasEachPackFile(string profile, string file, Type entityType)
        {
            File.Exists(PackPath(profile, file)).Should().BeTrue();
        }

        [TestCaseSource(nameof(Cases))]
        public void PackFile_ParsesIntoItsModel(string profile, string file, Type entityType)
        {
            var load = typeof(ApplicationDbContext)
                .GetMethod("LoadSeed", BindingFlags.Static | BindingFlags.NonPublic)!
                .MakeGenericMethod(entityType);
            var before = Environment.GetEnvironmentVariable("ORG_PROFILE");
            try
            {
                Environment.SetEnvironmentVariable("ORG_PROFILE", profile);
                ((IList)load.Invoke(null, new object[] { file })!).Count.Should().BeGreaterThan(0);
            }
            finally
            {
                Environment.SetEnvironmentVariable("ORG_PROFILE", before);
            }
        }

        [TestCaseSource(nameof(PackFiles))]
        public void DefaultPackFile_NamesNoInstitution((string File, Type EntityType) pack)
        {
            var text = File.ReadAllText(PackPath("default", pack.File));

            Regex.IsMatch(text, "haraganga|munshiganj|ghcaa|হরগঙ্গা|মুন্সিগঞ্জ", RegexOptions.IgnoreCase)
                .Should().BeFalse();
        }
    }
}
