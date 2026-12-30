namespace DKH.ApiManagementService.Api.Controllers.Webhooks.V1;

public sealed record UpdateWebhookSubscriptionRequest(
    string Name,
    string CallbackUrl,
    IReadOnlyList<string> Events,
    int RetryMaxAttempts = 5,
    int RetryBackoffSeconds = 30,
    bool DlqEnabled = true);
