using DKH.ApiManagementService.Contracts.ApiManagement.Models.ApiKey.v1;

namespace DKH.ApiManagementService.Application.Features.ApiKeys.Commands.RegenerateApiKey;

public sealed record RegenerateApiKeyResult(ApiKeyModel ApiKey, string RawKey);
