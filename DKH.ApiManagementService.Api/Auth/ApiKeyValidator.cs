using System.Security.Claims;
using DKH.ApiManagementService.Application.Features.Validation.ValidateApiKey;
using DKH.Platform.ApiKeyAuth;
using MediatR;

namespace DKH.ApiManagementService.Api.Auth;

/// <summary>
///     Validates API keys by delegating to the application layer via MediatR.
///     Used by <see cref="PlatformApiKeyAuthMiddleware" /> to authenticate HTTP requests.
/// </summary>
public sealed class ApiKeyValidator(IMediator mediator) : IPlatformApiKeyValidator
{
    public async Task<PlatformApiKeyValidationResult> ValidateAsync(string apiKey, CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new ValidateApiKeyQuery(apiKey), cancellationToken);

        if (!result.IsValid)
        {
            return PlatformApiKeyValidationResult.Invalid;
        }

        var claims = new List<Claim>();

        if (result.ApiKeyId.HasValue)
        {
            claims.Add(new Claim(ApiKeyClaims.ApiKeyId, result.ApiKeyId.Value.ToString()));
        }

        if (result.Scope.HasValue)
        {
            claims.Add(new Claim(ApiKeyClaims.Scope, result.Scope.Value.ToString().ToLowerInvariant()));
        }

        if (result.Permissions is { Count: > 0 })
        {
            claims.AddRange(result.Permissions.Select(p => new Claim(ApiKeyClaims.Permission, p)));
        }

        return new PlatformApiKeyValidationResult(
            IsValid: true,
            ClientName: result.ApiKeyId?.ToString(),
            Claims: claims);
    }
}
