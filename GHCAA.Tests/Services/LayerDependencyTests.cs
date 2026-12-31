using System.Reflection;
using FluentAssertions;
using GHCAA.API.Controllers;
using GHCAA.Application.Interfaces;
using GHCAA.Domain;
using GHCAA.Infrastructure.Services;

namespace GHCAA.Tests.Services;

[TestFixture]
public class LayerDependencyTests
{
    private static readonly Assembly Domain = typeof(MembershipRules).Assembly;
    private static readonly Assembly Application = typeof(IMemberService).Assembly;
    private static readonly Assembly Infrastructure = typeof(ElectionService).Assembly;
    private static readonly Assembly Api = typeof(ElectionsController).Assembly;

    private static IEnumerable<string> ProjectReferences(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(a => a.Name!).Where(n => n.StartsWith("GHCAA.", StringComparison.Ordinal));

    [Category("NFR-M1")]
    [Test]
    public void EachLayer_ReferencesOnlyTheLayersBelowIt()
    {
        ProjectReferences(Domain).Should().BeEmpty();
        ProjectReferences(Application).Should().BeSubsetOf(["GHCAA.Domain"]);
        ProjectReferences(Infrastructure).Should().BeSubsetOf(["GHCAA.Domain", "GHCAA.Application"]);
        ProjectReferences(Api).Should().BeSubsetOf(["GHCAA.Domain", "GHCAA.Application", "GHCAA.Infrastructure"]);
    }

    [Category("NFR-M1")]
    [Test]
    public void DomainAndApplication_DoNotReferenceTheDatabaseOrTheWebHost()
    {
        foreach (var assembly in new[] { Domain, Application })
        {
            assembly.GetReferencedAssemblies().Select(a => a.Name!)
                .Where(n => n.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
                    || n.StartsWith("Npgsql", StringComparison.Ordinal)
                    // Http.Features holds IFormFile, which the upload DTOs carry.
                    || (n.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal) && n != "Microsoft.AspNetCore.Http.Features"))
                .Should().BeEmpty($"{assembly.GetName().Name} must stay free of them");
        }
    }
}
