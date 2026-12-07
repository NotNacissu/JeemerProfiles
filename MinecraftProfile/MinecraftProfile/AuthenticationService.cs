
using Microsoft.Identity.Client;
using System;
using System.Threading.Tasks;

namespace MinecraftProfile;

public class AuthenticationService
{
    private const string ClientId = "ab0a302f-465e-45a5-b89c-dd829c54dd4b";

    private const string Authority =
        "https://login.microsoftonline.com/consumers";

    private static readonly string[] Scopes =
    {
        "XboxLive.signin",
        "XboxLive.offline_access"
    };

    private readonly IPublicClientApplication _app;

    public AuthenticationService()
    {
        _app = PublicClientApplicationBuilder
            .Create(ClientId)
            .WithAuthority(Authority)
            .WithRedirectUri("http://localhost")
            .Build();
    }

    public async Task<string> SignInAsync()
    {
        System.Diagnostics.Debug.WriteLine("STEP 1: Starting Microsoft sign-in");

        var result = await _app
            .AcquireTokenInteractive(Scopes)
            .WithUseEmbeddedWebView(false)
            .ExecuteAsync();

        System.Diagnostics.Debug.WriteLine("STEP 2: Microsoft sign-in completed");

        System.Diagnostics.Debug.WriteLine(
            $"STEP 3: Granted scopes: {string.Join(", ", result.Scopes)}");

        var parts = result.AccessToken.Split('.');

        System.Diagnostics.Debug.WriteLine(
            $"TOKEN SEGMENTS: {parts.Length}");

        for (int i = 0; i < parts.Length; i++)
        {
            System.Diagnostics.Debug.WriteLine(
                $"SEGMENT {i + 1} LENGTH: {parts[i].Length}");
        }

        var header = result.AccessToken.Split('.')[0];

        var headerJson = System.Text.Encoding.UTF8.GetString(
            Convert.FromBase64String(
                header.Replace('-', '+')
                      .Replace('_', '/') +
                new string('=', (4 - header.Length % 4) % 4)));

        System.Diagnostics.Debug.WriteLine($"TOKEN HEADER: {headerJson}");


        return result.AccessToken;
    }
}
