using DKH.ApiManagementService.Application.Features.Webhooks;

namespace DKH.ApiManagementService.Api.Controllers.Webhooks.V1;

public sealed record ListWebhookSubscriptionsResponse(
    IReadOnlyList<WebhookSubscriptionDto> Subscriptions,
    int TotalCount);
