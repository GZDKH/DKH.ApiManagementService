using DKH.ApiManagementService.Api.Grpc.Mappers;
using DKH.ApiManagementService.Application.Features.Modularity;
using DKH.ApiManagementService.Contracts.ApiManagement.Api.ModuleCatalog.v1;
using DKH.ApiManagementService.Contracts.ApiManagement.Models.Module.v1;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;

namespace DKH.ApiManagementService.Api.Grpc.Services;

// Read-only deployed-module catalog (components, editions, dependency graph) — the manifest every
// admin/storefront shell reads to render its navigation, not admin-sensitive data. The gateways
// proxy this per-user call without admin authority (Authorization is stripped by design), so the
// reads are anonymous and the capabilities endpoint can never 403. State transitions and
// entitlement grants stay admin-gated on their own services.
[AllowAnonymous]
public class ModuleCatalogGrpcService(ModuleOperations operations)
    : ModuleCatalogService.ModuleCatalogServiceBase
{
    public override async Task<ListComponentsResponse> ListComponents(ListComponentsRequest request, ServerCallContext context)
    {
        var snapshot = await operations.ListComponentsAsync(context.CancellationToken);
        var response = new ListComponentsResponse();
        response.Components.AddRange(snapshot.Components.Select(component => component.Manifest.ToComponentModel(component.State)));
        response.Components.AddRange(snapshot.ReportedComponents.Select(component => component.ToComponentModel()));
        return response;
    }

    public override async Task<ListEditionsResponse> ListEditions(ListEditionsRequest request, ServerCallContext context)
    {
        var editions = await operations.ListEditionsAsync(context.CancellationToken);

        var response = new ListEditionsResponse();
        response.Editions.AddRange(editions.Select(edition => edition.ToEditionModel()));
        return response;
    }

    public override async Task<ModuleDependencyGraphModel> GetDependencyGraph(GetDependencyGraphRequest request, ServerCallContext context)
    {
        var resolution = await operations.GetDependencyGraphAsync(context.CancellationToken);
        var model = new ModuleDependencyGraphModel();
        model.OrderedComponentIds.AddRange(resolution.Order);
        model.Problems.AddRange(resolution.Problems.Select(problem => new ModuleResolutionProblem
        {
            Kind = problem.Kind.ToProtoProblemKind(),
            ComponentId = problem.ComponentId,
            Detail = problem.Detail,
        }));

        return model;
    }
}
