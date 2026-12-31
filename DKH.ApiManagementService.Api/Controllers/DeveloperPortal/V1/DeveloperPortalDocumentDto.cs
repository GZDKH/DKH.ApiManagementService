namespace DKH.ApiManagementService.Api.Controllers.DeveloperPortal.V1;

public sealed record DeveloperPortalDocumentDto(
    string Name,
    string Title,
    string OpenApiUrl,
    string ScalarUrl,
    string SwaggerUrl);
