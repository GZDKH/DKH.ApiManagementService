namespace DKH.ApiManagementService.Application.Features.Webhooks.Queries.ListWebhookSubscriptions;

public sealed record ListWebhookSubscriptionsResult(
    IReadOnlyList<WebhookSubscriptionDto> Subscriptions,
    int TotalCount);
