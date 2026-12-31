using DKH.ApiManagementService.Contracts.ApiManagement.Models.ApiKeyUsage.v1;

namespace DKH.ApiManagementService.Application.Features.Usage.GetUsageHistory;

public sealed record GetUsageHistoryResult(IReadOnlyList<ApiKeyUsageModel> Records, int TotalCount);
