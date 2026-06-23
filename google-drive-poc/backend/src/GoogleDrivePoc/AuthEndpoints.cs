using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace GoogleDrivePoc;

/// <summary>
/// Google OAuth2 endpoints: the authorization-code (web server) handshake and token lifecycle
/// (start consent, handle the redirect, revoke).
/// </summary>
public static class AuthEndpoints
{
    // POC: a single fixed user identity. In a real app this comes from the authenticated user (JWT).
    private const string PocUserId = "poc-user";

    public static void Map(WebApplication app)
    {
        var group = app
            .MapGroup("/api/v1/auth/google")
            .WithTags("Google OAuth");

        group.MapGet("/init", Init);
        group.MapGet("/callback", Callback);
        group.MapPost("/revoke", Revoke);
    }

    /// <summary>
    /// Starts the connection flow: returns the OAuth2 consent URL the browser must navigate to.
    /// </summary>
    private static Ok<InitResponse> Init(GoogleConnectorService connector)
    {
        var state = Guid.NewGuid().ToString("N");
        var authorizationUrl = connector.BuildAuthorizationUrl(state);

        return TypedResults.Ok(new InitResponse(authorizationUrl));
    }

    /// <summary>
    /// OAuth2 redirect target: exchanges the authorization code for tokens, then redirects the browser
    /// back to the frontend with a status flag.
    /// </summary>
    private static async Task<RedirectHttpResult> Callback(
        GoogleConnectorService connector,
        IOptions<GoogleOAuthOptions> options,
        string? code,
        string? error,
        CancellationToken cancellationToken)
    {
        var frontend = options.Value.FrontendUrl.TrimEnd('/');

        if (!string.IsNullOrEmpty(error) || string.IsNullOrEmpty(code))
            return TypedResults.Redirect($"{frontend}/connected?status=error");

        try
        {
            await connector.ExchangeCodeAsync(code, PocUserId, cancellationToken);
            return TypedResults.Redirect($"{frontend}/connected?status=success");
        }
        catch
        {
            // Map any exchange failure to a clean error redirect — no exception detail leaks to the browser.
            return TypedResults.Redirect($"{frontend}/connected?status=error");
        }
    }

    /// <summary>
    /// Revokes the connected Google credential and clears it locally.
    /// </summary>
    private static async Task<Ok<RevokeResult>> Revoke(
        GoogleConnectorService connector,
        CancellationToken cancellationToken)
    {
        var revoked = await connector.RevokeAsync(PocUserId, cancellationToken);
        return TypedResults.Ok(new RevokeResult(revoked));
    }
}

public sealed record InitResponse(string AuthorizationUrl);

public sealed record RevokeResult(bool Revoked);
