using DKH.ApiManagementService.Api.Grpc.Mappers;
using DKH.ApiManagementService.Application.Features.Modularity;
using DKH.ApiManagementService.Contracts.ApiManagement.Api.ModuleState.v1;
using DKH.ApiManagementService.Contracts.ApiManagement.Models.Module.v1;
using DKH.ApiManagementService.Domain.Entities;
using Grpc.Core;
using Microsoft.AspNetCore.Authorization;

namespace DKH.ApiManagementService.Api.Grpc.Services;

[Authorize(Policy = ApiManagementServiceAuthorizationPolicies.ApiManagementAdminAccess)]
public class ModuleStateGrpcService(ModuleOperations operations)
    : ModuleStateService.ModuleStateServiceBase
{
    public override async Task<ModuleStateModel> InstallModule(InstallModuleRequest request, ServerCallContext context)
    {
        var entity = await operations.InstallAsync(request.ModuleId, request.Version, context.CancellationToken);
        return entity.ToStateModel();
    }

    // A host service (e.g. PaymentService) reports a side-load plugin it loaded so the plugin appears
    // in the unified module catalog (it has no module.json in this service's directory). Anonymous like
    // GetModuleState — an internal service-to-service call on the docker network; the catalog is
    // non-sensitive display data and the network boundary is the control. Upsert by component id.
    [AllowAnonymous]
    public override async Task<ModuleComponentModel> ReportComponent(ReportComponentRequest request, ServerCallContext context)
    {
        var component = request.Component;
        if (component is null || string.IsNullOrWhiteSpace(component.Id))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "ReportComponent requires a component with an id."));
        }

        var kind = component.Kind switch
        {
            ModuleKind.Plugin => "Plugin",
            ModuleKind.Service => "Service",
            _ => "Unspecified",
        };
        var name = component.Name?.Values.ToDictionary(pair => pair.Key, pair => pair.Value) ?? [];
        var description = component.Description is { Values.Count: > 0 }
            ? component.Description.Values.ToDictionary(pair => pair.Key, pair => pair.Value)
            : null;
        var provides = component.Provides.Select(capability => new ReportedCapability(capability.Id, capability.Version)).ToList();
        var requires = component.Requires.Select(dependency => new ReportedDependency(dependency.CapabilityId, dependency.VersionRange)).ToList();
        var state = component.State.ToLifecycleState();

        await operations.ReportComponentAsync(new ReportedComponentInput(component.Id, kind, name, component.Version,
            description, component.Category, provides, requires, component.RequiresEntitlement, state), context.CancellationToken);
        return component;
    }

    public override async Task<ModuleStateModel> EnableModule(EnableModuleRequest request, ServerCallContext context)
        => (await operations.EnableAsync(request.ModuleId, context.CancellationToken))?.ToStateModel()
            ?? throw new RpcException(new Status(StatusCode.NotFound, $"Module '{request.ModuleId}' is not installed."));

    public override async Task<ModuleStateModel> DisableModule(DisableModuleRequest request, ServerCallContext context)
        => (await operations.DisableAsync(request.ModuleId, context.CancellationToken))?.ToStateModel()
            ?? throw new RpcException(new Status(StatusCode.NotFound, $"Module '{request.ModuleId}' is not installed."));

    // Read-only lifecycle state of a deployed module — part of the capabilities manifest every shell
    // reads. Anonymous (overrides the class-level admin gate) so the gateways' per-user proxy call can
    // resolve module state without admin authority. Install/Enable/Disable stay admin-gated.
    [AllowAnonymous]
    public override async Task<ModuleStateModel> GetModuleState(GetModuleStateRequest request, ServerCallContext context)
    {
        var entity = await operations.GetStateAsync(request.ModuleId, context.CancellationToken);
        return entity?.ToStateModel()
            ?? throw new RpcException(new Status(StatusCode.NotFound, $"Module '{request.ModuleId}' has no recorded state."));
    }
}
