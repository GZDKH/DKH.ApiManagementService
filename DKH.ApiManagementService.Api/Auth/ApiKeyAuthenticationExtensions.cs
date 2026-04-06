using Microsoft.AspNetCore.Authentication;

namespace DKH.ApiManagementService.Api.Auth;

/// <summary>
///     Extension methods for registering API key authentication.
/// </summary>
public static class ApiKeyAuthenticationExtensions
{
    /// <summary>
    ///     The authentication scheme name used for X-Api-Key header authentication.
    /// </summary>
    public const string SchemeName = "ApiKey";

    /// <summary>
    ///     Adds API key authentication using the X-Api-Key header.
    /// </summary>
    public static AuthenticationBuilder AddApiKeyAuthentication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        return services
            .AddAuthentication(SchemeName)
            .AddScheme<AuthenticationSchemeOptions, ApiKeyAuthenticationHandler>(SchemeName, _ => { });
    }
}
