using DKH.CommerceNetworkService.IntegrationTests.Architecture;
using Microsoft.CodeAnalysis.CSharp;

namespace DKH.ApiManagementService.Tests.Architecture.A71;

internal static class ApiManagementBoundaryChecks
{
    private const string Abstractions = "DKH.ApiManagementService.Application.Abstractions.";
    private const string Entities = "DKH.ApiManagementService.Domain.Entities.";

    private static readonly string[] Repositories =
    [
        Abstractions + "IApiKeyRepository",
        Abstractions + "IApiKeyUsageRepository",
        Abstractions + "IAiProviderRepository",
        Abstractions + "IAppDbContext",
        Abstractions + "IModuleManifestSource",
    ];

    private static readonly string[] Applications =
    [
        "MediatR.IMediator",
        "DKH.ApiManagementService.Application.Features.Modularity.ModuleOperations",
        "DKH.Platform.Authorization.ResourceAccess.IResourceAccessGrantsService",
        "DKH.Platform.Authorization.ResourceAccess.IResourceAccessChecker",
        "DKH.Platform.Modularity.IPlatformModuleEntitlementProvider",
    ];

    private static readonly string[] Decisions =
    [
        Entities + "ModuleStateEntity",
        Entities + "ReportedModuleComponentEntity",
        "DKH.Platform.Modularity.PlatformModuleDependencyResolver",
    ];

    private static readonly string[] TechnicalWrappers = ["Microsoft.AspNetCore.Mvc.ControllerBase"];

    internal sealed record Result(string Kind, string Route, ProductionAnalysis Analysis);

    internal static Result[] Analyze(CSharpCompilation compilation, Func<string, string>? fullAssemblyPath = null)
    {
        SemanticCompilationFixture.RequireCompilation(compilation);
        var entries = ApiManagementTransportInventory.Discover(compilation, fullAssemblyPath);
        if (entries.Count(entry => entry.Kind == "MVC") != 7 || entries.Count(entry => entry.Kind == "gRPC") != 39)
        {
            throw new InvalidOperationException("API transport inventory changed; review the new scope before enforcement.");
        }

        return [.. entries.Select(entry =>
        {
            var method = entry.Method;
            var roles = new ProductionRoles(method.ContainingType.ToDisplayString(), method.Name,
                Repositories, Applications, Decisions, TechnicalWrappers, method.GetDocumentationCommentId());
            return new Result(entry.Kind, entry.Route, ProductionBoundaryKernel.Analyze(compilation, roles));
        })];
    }

    internal static void RequireClean(IReadOnlyList<Result> report)
    {
        var violations = report.SelectMany(entry => entry.Analysis.Findings.Select(finding => (entry.Route, Finding: finding))).ToArray();
        if (violations.Length > 0)
        {
            throw new InvalidOperationException($"{violations.Length} A7.1 findings:" + Environment.NewLine
                + string.Join(Environment.NewLine, violations.Select(item =>
                    $"{item.Route} {item.Finding.Kind} {item.Finding.Target} at {item.Finding.Path}:{item.Finding.Line}")));
        }
    }
}
