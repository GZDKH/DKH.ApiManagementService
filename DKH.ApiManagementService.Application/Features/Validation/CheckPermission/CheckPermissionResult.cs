namespace DKH.ApiManagementService.Application.Features.Validation.CheckPermission;

public sealed record CheckPermissionResult(bool IsAllowed, string? ErrorReason = null);
