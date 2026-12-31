using DKH.ApiManagementService.Domain.Entities;

namespace DKH.ApiManagementService.Application.Features.Webhooks;

public static class WebhookSubscriptionMapper
{
    public static WebhookSubscriptionDto ToDto(this WebhookSubscriptionEntity entity)
    {
        return new WebhookSubscriptionDto(
            entity.Id,
            entity.ApiKeyId,
            entity.CustomerId,
            entity.Name,
            entity.CallbackUrl,
            [.. entity.Events],
            entity.SigningSecretPrefix,
            entity.Status,
            entity.RetryMaxAttempts,
            entity.RetryBackoffSeconds,
            entity.DlqEnabled,
            entity.LastDeliveryAt,
            entity.LastDeliverySucceeded,
            entity.LastDeliveryStatusCode,
            entity.LastDeliveryError,
            entity.FailureCount,
            entity.LastRotatedAt,
            entity.RotationCount);
    }
}
