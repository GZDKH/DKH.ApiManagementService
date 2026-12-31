using DKH.ApiManagementService.Domain.Entities;
using DKH.ApiManagementService.Domain.Enums;

namespace DKH.ApiManagementService.Application.Features.Modularity;

public sealed record ReportedComponentInput(string Id, string Kind, Dictionary<string, string> Name,
    string Version, Dictionary<string, string>? Description, string? Category,
    List<ReportedCapability> Provides, List<ReportedDependency> Requires,
    string? RequiresEntitlement, ModuleLifecycleState State);
