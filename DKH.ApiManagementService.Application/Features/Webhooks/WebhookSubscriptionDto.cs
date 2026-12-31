using DKH.ApiManagementService.Domain.Enums;

namespace DKH.ApiManagementService.Application.Features.Webhooks;

public sealed record WebhookSubscriptionDto(
    Guid Id,
    Guid? ApiKeyId,
    Guid? CustomerId,
    string Name,
    string CallbackUrl,
    IReadOnlyList<string> Events,
    string SigningSecretPrefix,
    WebhookSubscriptionStatus Status,
    int RetryMaxAttempts,
    int RetryBackoffSeconds,
    bool DlqEnabled,
    DateTimeOffset? LastDeliveryAt,
    bool? LastDeliverySucceeded,
    int? LastDeliveryStatusCode,
    string? LastDeliveryError,
    int FailureCount,
    DateTimeOffset? LastRotatedAt,
    int RotationCount);
