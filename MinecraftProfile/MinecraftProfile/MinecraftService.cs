
using System;
using System.Text;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

namespace MinecraftProfile;

public class MinecraftService
{
    private static readonly HttpClient Http = new();

    public async Task<(string Token, string UserHash)> GetXboxTokenAsync(
        string microsoftAccessToken)
    {
        var request = new
        {
            Properties = new
            {
                AuthMethod = "RPS",
                SiteName = "user.auth.xboxlive.com",
                RpsTicket = $"d={microsoftAccessToken}"
            },
            RelyingParty = "http://auth.xboxlive.com",
            TokenType = "JWT"
        };


        using var httpRequest = new HttpRequestMessage(
        HttpMethod.Post,
        "https://user.auth.xboxlive.com/user/authenticate");

        httpRequest.Headers.Add("x-xbl-contract-version", "1");
        httpRequest.Headers.Add("Accept", "application/json");
        httpRequest.Content = new StringContent(
        JsonSerializer.Serialize(request),
        Encoding.UTF8,
        "application/json");

        using var response = await Http.SendAsync(httpRequest);





        string json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception(
                $"Xbox authentication failed\n" +
                $"Status: {(int)response.StatusCode} {response.StatusCode}\n" +
                $"Response: {json}");
        }

        using var document = JsonDocument.Parse(json);

        string token = document.RootElement
            .GetProperty("Token")
            .GetString()!;

        string userHash = document.RootElement
            .GetProperty("DisplayClaims")
            .GetProperty("xui")[0]
            .GetProperty("uhs")
            .GetString()!;


        System.Diagnostics.Debug.WriteLine(
            $"XBOX TOKEN LENGTH: {token.Length}");

        System.Diagnostics.Debug.WriteLine(
            $"XBOX TOKEN SEGMENTS: {token.Split('.').Length}");

        System.Diagnostics.Debug.WriteLine(
            $"XBOX USER HASH LENGTH: {userHash.Length}");

        return (token, userHash);
    }


    //recieves the xsts token
    public async Task<string> GetXstsTokenAsync(string xboxLiveToken)
    {
        var request = new
        {
            Properties = new
            {
                SandboxId = "RETAIL",
                UserTokens = new[] { xboxLiveToken }
            },
            RelyingParty = "rp://api.minecraftservices.com/",
            TokenType = "JWT"
        };

        using var httpRequest = new HttpRequestMessage(
            HttpMethod.Post,
            "https://xsts.auth.xboxlive.com/xsts/authorize");

        httpRequest.Headers.Add("x-xbl-contract-version", "1");
        httpRequest.Headers.Add("Accept", "application/json");

        httpRequest.Content = new StringContent(
            JsonSerializer.Serialize(request),
            Encoding.UTF8,
            "application/json");

        using var response = await Http.SendAsync(httpRequest);

        string json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception(
                $"XSTS authentication failed\n" +
                $"Status: {(int)response.StatusCode} {response.StatusCode}\n" +
                $"Response: {json}");
        }

        using var document = JsonDocument.Parse(json);

        return document.RootElement
            .GetProperty("Token")
            .GetString()!;
    }



    //gets minecraft token in exchange for the xsts token
    public async Task<string> GetMinecraftAccessTokenAsync(
        string xstsToken,
        string userHash)
    {
        var request = new
        {
            identityToken = $"XBL3.0 x={userHash};{xstsToken}"
        };

        using var response = await Http.PostAsJsonAsync(
            "https://api.minecraftservices.com/authentication/login_with_xbox",
            request);

        string json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception(
                $"Minecraft authentication failed: {response.StatusCode}\n{json}");
        }

        using var document = JsonDocument.Parse(json);

        return document.RootElement
            .GetProperty("access_token")
            .GetString()!;
    }



    //checks for java edition


    public async Task<bool> HasJavaEditionAsync(string minecraftAccessToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "https://api.minecraftservices.com/entitlements/mcstore");

        request.Headers.TryAddWithoutValidation(
            "Authorization",
            $"Bearer {minecraftAccessToken}");

        using var response = await Http.SendAsync(request);

        string json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception(
                $"Ownership check failed: {response.StatusCode}\n{json}");
        }

        using var document = JsonDocument.Parse(json);

        if (!document.RootElement.TryGetProperty("items", out var items))
            return false;

        foreach (var item in items.EnumerateArray())
        {
            string? name = item.GetProperty("name").GetString();

            if (name == "game_minecraft" || name == "product_minecraft")
                return true;
        }

        return false;
    }


    //recieves minecraft uuid, skin, username

    public async Task<(string Id, string Name, string? SkinUrl, string? SkinVariant)>
        GetJavaProfileAsync(string minecraftAccessToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            "https://api.minecraftservices.com/minecraft/profile");

        request.Headers.TryAddWithoutValidation(
            "Authorization",
            $"Bearer {minecraftAccessToken}");

        using var response = await Http.SendAsync(request);

        string json = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            throw new Exception(
                $"Profile retrieval failed: {response.StatusCode}\n{json}");
        }

        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        string id = root.GetProperty("id").GetString()!;
        string name = root.GetProperty("name").GetString()!;

        string? skinUrl = null;
        string? skinVariant = null;

        if (root.TryGetProperty("skins", out var skins) &&
            skins.GetArrayLength() > 0)
        {
            var skin = skins[0];

            if (skin.TryGetProperty("url", out var url))
                skinUrl = url.GetString();

            if (skin.TryGetProperty("variant", out var variant))
                skinVariant = variant.GetString();
        }

        return (id, name, skinUrl, skinVariant);
    }



}
