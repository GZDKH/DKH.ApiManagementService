using DKH.ApiManagementService.Domain.Entities;
using DKH.ApiManagementService.Domain.Enums;
using DKH.Platform.Modularity;

namespace DKH.ApiManagementService.Application.Features.Modularity;

public sealed record ModuleCatalogSnapshot(
    IReadOnlyList<(PlatformModuleManifest Manifest, ModuleLifecycleState? State)> Components,
    IReadOnlyList<ReportedModuleComponentEntity> ReportedComponents);
