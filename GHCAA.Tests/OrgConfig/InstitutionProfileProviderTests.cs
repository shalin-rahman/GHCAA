using FluentAssertions;
using GHCAA.Domain;
using GHCAA.Infrastructure.Profiles;
using NUnit.Framework;

namespace GHCAA.Tests.OrgConfig
{
    [TestFixture]
    public class InstitutionProfileProviderTests
    {
        private static readonly string ShippedRoot = Path.Combine(AppContext.BaseDirectory, "profiles");
        private string _root = null!;

        [SetUp]
        public void SetUp()
        {
            _root = Directory.CreateTempSubdirectory("profiles").FullName;
            Write("default", "org-config.json",
                File.ReadAllText(Path.Combine(ShippedRoot, "default", "org-config.json")));
        }

        [TearDown]
        public void TearDown() => Directory.Delete(_root, recursive: true);

        private void Write(string profile, string file, string content)
        {
            Directory.CreateDirectory(Path.Combine(_root, profile));
            File.WriteAllText(Path.Combine(_root, profile, file), content);
        }

        [Test]
        public void ShippedDefaultPack_IsValid_AndCarriesNoRealInstitution()
        {
            var provider = new InstitutionProfileProvider(ShippedRoot, null);
            var config = provider.GetOrgConfig();

            provider.ProfileName.Should().Be("default");
            config.Workflow.MembershipTypes.Should().BeEquivalentTo(Enum.GetNames<Enums.MembershipType>());
            File.ReadAllText(provider.ResolvePath("org-config.json")!)
                .Should().NotContainAny("GHC", "Haraganga");
        }

        [Test]
        public void PartialProfile_UsesItsOwnFiles_AndFallsBackForTheRest()
        {
            Write("acme", "seo.json", "{}");

            var provider = new InstitutionProfileProvider(_root, "acme");

            provider.ResolvePath("seo.json").Should().Be(Path.Combine(_root, "acme", "seo.json"));
            provider.ResolvePath("org-config.json").Should().Be(Path.Combine(_root, "default", "org-config.json"));
            provider.ResolvePath("lookups.json").Should().BeNull();
        }

        [Test]
        public void ResolvePath_DoesNotLeaveTheProfileFolder()
        {
            File.WriteAllText(Path.Combine(_root, "outside.json"), "{}");

            new InstitutionProfileProvider(_root, null).ResolvePath("../outside.json").Should().BeNull();
        }

        [TestCase("../default")]
        [TestCase("no-such-profile")]
        public void BadProfileName_Throws(string name)
        {
            var act = () => new InstitutionProfileProvider(_root, name);

            act.Should().Throw<InvalidOperationException>();
        }

        [Test]
        public void MissingKeys_AreAllListed()
        {
            Write("acme", "org-config.json", """{ "orgId": "acme", "localization": { "supportedLocales": ["en"] } }""");

            var act = () => new InstitutionProfileProvider(_root, "acme");

            act.Should().Throw<InvalidOperationException>().Which.Message
                .Should().Contain("branding.shortName")
                .And.Contain("localization.locales.en.orgName");
        }

        [TestCase("{ not json")]
        [TestCase("[]")]
        public void UnreadableOrgConfig_Throws(string json)
        {
            Write("acme", "org-config.json", json);

            var act = () => new InstitutionProfileProvider(_root, "acme");

            act.Should().Throw<InvalidOperationException>();
        }
    }
}
