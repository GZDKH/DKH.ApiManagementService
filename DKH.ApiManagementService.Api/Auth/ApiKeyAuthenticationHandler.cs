using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using DKH.ApiManagementService.Application.Abstractions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace DKH.ApiManagementService.Api.Auth;

/// <summary>
///     ASP.NET Core authentication handler for X-Api-Key header authentication.
///     Validates the raw API key by computing its SHA-256 hash and looking it up in the repository.
///     On success, builds a <see cref="ClaimsPrincipal" /> with api_key_id, scope, and permission claims.
/// </summary>
public sealed class ApiKeyAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder,
    IApiKeyRepository repository)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    private const string HeaderName = "X-Api-Key";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(HeaderName, out var apiKeyHeader)
            || string.IsNullOrWhiteSpace(apiKeyHeader))
        {
            return AuthenticateResult.NoResult();
        }

        var rawKey = apiKeyHeader.ToString();
        var keyHash = ComputeHash(rawKey);

        var entity = await repository.GetByKeyHashAsync(keyHash, Context.RequestAborted);

        if (entity is null)
        {
            return AuthenticateResult.Fail("API key not found.");
        }

        if (entity.IsExpired())
        {
            return AuthenticateResult.Fail("API key is expired.");
        }

        if (!entity.IsActive())
        {
            return AuthenticateResult.Fail("API key is revoked.");
        }

        entity.RecordUsage();
        await repository.UpdateAsync(entity, Context.RequestAborted);

        var claims = new List<Claim>
        {
            new("api_key_id", entity.Id.ToString()),
            new("scope", entity.Scope.ToString().ToLowerInvariant()),
        };

        claims.AddRange(entity.Permissions.Select(p => new Claim("permission", p)));

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        return AuthenticateResult.Success(ticket);
    }

    private static string ComputeHash(string input)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexStringLower(hash);
    }
}
