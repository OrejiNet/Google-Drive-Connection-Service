using Google.Apis.Auth.OAuth2;
using Google.Apis.Auth.OAuth2.Flows;
using Google.Apis.Auth.OAuth2.Requests;
using Google.Apis.Auth.OAuth2.Responses;
using Google.Apis.Drive.v3;
using Google.Apis.Services;
using Google.Apis.Util.Store;
using Microsoft.Extensions.Options;

namespace GoogleDrivePoc;

/// <summary>
/// Encapsulates the Google OAuth2 authorization-code (web server) flow used by the connector endpoints.
/// </summary>
public sealed class GoogleConnectorService
{
    private const string AppName = "poc-google-drive-api";
    private const string TokenStore = "token_store";
    private const string AuthorizationEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";

    private readonly GoogleOAuthOptions _options;
    private readonly GoogleAuthorizationCodeFlow _flow;

    public GoogleConnectorService(IOptions<GoogleOAuthOptions> options)
    {
        _options = options.Value;
        _flow = new GoogleAuthorizationCodeFlow(new GoogleAuthorizationCodeFlow.Initializer
        {
            ClientSecrets = new ClientSecrets
            {
                ClientId = _options.ClientId,
                ClientSecret = _options.ClientSecret
            },
            Scopes = _options.Scopes,
            DataStore = new FileDataStore(TokenStore, fullPath: false)
        });
    }

    /// <summary>Steps 2-3: builds the Google consent URL the browser is redirected to.</summary>
    public string BuildAuthorizationUrl(string state)
    {
        var request = new GoogleAuthorizationCodeRequestUrl(new Uri(AuthorizationEndpoint))
        {
            ClientId = _options.ClientId,
            Scope = string.Join(" ", _options.Scopes),
            RedirectUri = _options.RedirectUri,
            AccessType = "offline",
            Prompt = "consent",
            State = state
        };

        return request.Build().ToString();
    }

    /// <summary>Step 6: exchanges the authorization code for tokens and persists them in the data store.</summary>
    public Task<TokenResponse> ExchangeCodeAsync(string code, string userId, CancellationToken ct)
        => _flow.ExchangeCodeForTokenAsync(userId, code, _options.RedirectUri, ct);

    /// <summary>Rebuilds a DriveService from the persisted credential — used to prove the connection works.</summary>
    public async Task<DriveService?> TryCreateDriveServiceAsync(string userId, CancellationToken ct)
    {
        var token = await _flow.LoadTokenAsync(userId, ct);
        if (token is null)
            return null;

        var credential = new UserCredential(_flow, userId, token);

        return new DriveService(new BaseClientService.Initializer
        {
            HttpClientInitializer = credential,
            ApplicationName = AppName
        });
    }

    /// <summary>Revokes the stored credential at Google and removes it from the local data store.</summary>
    public async Task<bool> RevokeAsync(string userId, CancellationToken ct)
    {
        var token = await _flow.LoadTokenAsync(userId, ct);
        if (token is null)
            return false;

        var toRevoke = token.RefreshToken ?? token.AccessToken;
        try
        {
            await _flow.RevokeTokenAsync(userId, toRevoke, ct);
        }
        catch
        {
            // If the remote revoke call fails, still drop the local token so the app reflects "disconnected".
            await _flow.DeleteTokenAsync(userId, ct);
        }

        return true;
    }
}
