namespace DKH.ApiManagementService.Domain.Entities;

/// <summary>A capability this component depends on, with an optional version range.</summary>
public sealed record ReportedDependency(string CapabilityId, string VersionRange);
