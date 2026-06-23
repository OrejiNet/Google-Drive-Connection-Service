namespace GoogleDrivePoc;

/// <summary>
/// OAuth2 settings for Google sign-in. Bound from the "GoogleOAuth" section of appsettings.json.
/// Use OAuth client credentials of type "Web application" (NOT Desktop) and register the RedirectUri
/// in Google Cloud Console.
/// </summary>
public sealed class GoogleOAuthOptions
{
    public const string SectionName = "GoogleOAuth";

    /// <summary>OAuth2 client id, e.g. xxxx.apps.googleusercontent.com</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>OAuth2 client secret.</summary>
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>Must match a redirect URI registered in Google Cloud Console and point to the /callback endpoint.</summary>
    public string RedirectUri { get; set; } = "http://localhost:5080/api/v1/auth/google/callback";

    /// <summary>Where the backend sends the browser back to after the callback completes.</summary>
    public string FrontendUrl { get; set; } = "http://localhost:4200";

    /// <summary>
    /// Scopes requested during consent. Default is empty on purpose: the .NET configuration binder
    /// APPENDS bound array values to a non-empty default, which would duplicate the scope. The real
    /// value comes from appsettings.json.
    /// </summary>
    public string[] Scopes { get; set; } = [];
}
