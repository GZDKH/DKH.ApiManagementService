using DKH.ApiManagementService.Contracts.ApiManagement.Models.ApiKey.v1;

namespace DKH.ApiManagementService.Application.Features.ApiKeys.Queries.ListApiKeys;

public sealed record ListApiKeysResult(IReadOnlyList<ApiKeyModel> ApiKeys, int TotalCount);
