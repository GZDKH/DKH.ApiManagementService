using DKH.ApiManagementService.Contracts.ApiManagement.Models.AiProvider.v1;

namespace DKH.ApiManagementService.Application.Features.AiProviders.Queries.ListAiProviders;

public sealed record ListAiProvidersResult(IReadOnlyList<AiProviderModel> Providers, int TotalCount);
