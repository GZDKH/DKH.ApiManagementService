using DKH.CommerceNetworkService.IntegrationTests.Architecture;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace DKH.ApiManagementService.Tests.Architecture.A71;

public sealed partial class TransportInventoryTests
{
    private static readonly Lazy<(SemanticCompilationFixture Fixture, CompilerTargetAdmission Admission)> CanonicalOwner = new(CreateCanonicalOwner);

    [Fact]
    public void Canonical_boundary_accepts_every_registered_route()
    {
        var (fixture, admission) = CanonicalOwner.Value;
        fixture.VerifyCapturedInputs();
        var report = ApiManagementBoundaryChecks.Analyze(fixture.Compilation, path => ResolveFullAssembly(admission, path));
        Assert.Equal(ExpectedRoutes, report.Select(entry => (entry.Kind, entry.Route)));
        var movedRoutes = new HashSet<string>(StringComparer.Ordinal)
        {
            "GetDependencyGraph", "ListComponents", "ListEditions", "ListEntitlements", "DisableModule",
            "EnableModule", "GetModuleState", "InstallModule", "ReportComponent",
        };
        var moved = report.Where(entry => movedRoutes.Contains(entry.Route.Split('/')[^1])).ToArray();
        Assert.Equal(9, moved.Length);
        Assert.All(moved, entry => Assert.Equal(1, entry.Analysis.ApplicationDelegations));
        ApiManagementBoundaryChecks.RequireClean(report);
        fixture.VerifyCapturedInputs();
    }

    [Theory]
    [InlineData("((Microsoft.EntityFrameworkCore.DbContext)null!).SaveChanges();", "Persistence")]
    [InlineData("_ = ((DKH.ApiManagementService.Application.Abstractions.IModuleManifestSource)null!).GetEditionsAsync(context.CancellationToken);", "Repository")]
    public void Canonical_boundary_refuses_direct_transport_dependencies(string statement, string expectedKind)
    {
        var (fixture, admission) = CanonicalOwner.Value;
        fixture.VerifyCapturedInputs();
        var original = fixture.Compilation.SyntaxTrees.Single(tree => Path.GetFileName(tree.FilePath) == "ModuleCatalogGrpcService.cs");
        var method = original.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>()
            .Single(candidate => candidate.Identifier.ValueText == "ListEditions");
        var body = method.Body!;
        var amended = original.WithRootAndOptions(original.GetRoot().ReplaceNode(body,
            body.WithStatements(body.Statements.Insert(0, SyntaxFactory.ParseStatement(statement)))), original.Options);
        var candidate = fixture.Compilation.ReplaceSyntaxTree(original, amended);
        SemanticCompilationFixture.RequireCompilation(candidate);
        var report = ApiManagementBoundaryChecks.Analyze(candidate, path => ResolveFullAssembly(admission, path));
        Assert.Contains(report.Single(entry => entry.Route.EndsWith("/ListEditions", StringComparison.Ordinal)).Analysis.Findings,
            finding => finding.Kind == expectedKind);
        Assert.Throws<InvalidOperationException>(() => ApiManagementBoundaryChecks.RequireClean(report));
        fixture.VerifyCapturedInputs();
    }

    [Fact]
    public void Canonical_inventory_refuses_unadmitted_metadata()
    {
        var (_, admission) = CanonicalOwner.Value;
        var root = Path.GetDirectoryName(Path.GetDirectoryName(FindApiProject()))!;
        Assert.Throws<InvalidOperationException>(() => ResolveFullAssembly(admission, Path.Combine(root, "global.json")));
    }

    private static (SemanticCompilationFixture, CompilerTargetAdmission) CreateCanonicalOwner()
    {
        const string owner = "DKH.ApiManagementService";
        var root = Path.GetDirectoryName(Path.GetDirectoryName(FindApiProject()))!;
        var target = new CompilerOwnerTarget(owner, CompilerTargetAdmission.ReadSourceEpoch(root, owner), root,
            ApiName + "/" + ApiName + ".csproj", ApiName, "net11.0");
        CompilerTargetAdmission.VerifyIdentity(target);
        CompilerTargetAdmission.VerifyPinnedOwnerSdk(target, "11.0.101");
        var admission = CompilerTargetAdmission.FromCurrentBuild(target);
        var fixture = SemanticCompilationFixture.CreateProduction(target, admission);
        fixture.VerifyCapturedInputs();
        return (fixture, admission);
    }

    private static string ResolveFullAssembly(CompilerTargetAdmission admission, string referencePath)
    {
        var path = Path.GetFullPath(referencePath);
        var owner = admission.OwnerReferences.SingleOrDefault(value => value.Reference.Path == path);
        if (owner is not null)
        {
            owner.Reference.Verify();
            owner.FullAssembly.Verify();
            return owner.FullAssembly.Path;
        }

        var external = admission.ExternalBuildInputs.SingleOrDefault(value => value.Path == path)
            ?? throw new InvalidOperationException("gRPC metadata reference is outside both admitted closures: " + Path.GetFileName(path));
        external.Verify();
        return external.Path;
    }
}
