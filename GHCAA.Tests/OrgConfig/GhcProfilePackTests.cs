using System.Text.Json;
using FluentAssertions;
using GHCAA.Infrastructure.Data;
using GHCAA.Infrastructure.Profiles;
using GHCAA.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using NUnit.Framework;

namespace GHCAA.Tests.OrgConfig
{
    [TestFixture]
    public class GhcProfilePackTests
    {
        [Test]
        public async Task OrgConfig_MatchesTheBuiltInDefaults()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;
            using var db = new ApplicationDbContext(options);
            using var cache = new MemoryCache(new MemoryCacheOptions());

            // An empty database makes the service return its hardcoded values.
            var builtIn = await new OrgConfigService(db, cache).GetConfigAsync();

            var root = Path.Combine(AppContext.BaseDirectory, "profiles");
            var pack = new InstitutionProfileProvider(root, "ghc").GetOrgConfig();

            JsonSerializer.Serialize(pack).Should().Be(JsonSerializer.Serialize(builtIn));
        }
    }
}
