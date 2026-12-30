namespace DKH.ApiManagementService.Api.Controllers.Webhooks.V1;

public sealed record CreateWebhookSubscriptionRequest(
    string Name,
    string CallbackUrl,
    IReadOnlyList<string> Events,
    string SigningSecret,
    int RetryMaxAttempts = 5,
    int RetryBackoffSeconds = 30,
    bool DlqEnabled = true);
