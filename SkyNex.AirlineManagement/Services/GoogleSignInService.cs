using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Google.Apis.Auth;

namespace SkyNex.AirlineManagement.Services;

public static class GoogleSignInService
{
    private static readonly HttpClient Http = new();
    private const string AuthEndpoint = "https://accounts.google.com/o/oauth2/v2/auth";
    private const string TokenEndpoint = "https://oauth2.googleapis.com/token";

    public static bool IsConfigured => !string.IsNullOrWhiteSpace(ClientId);

    private static string ClientId =>
        Environment.GetEnvironmentVariable("SKYNEX_GOOGLE_CLIENT_ID")?.Trim() ?? "";

    public static async Task<GoogleIdentity> SignInAsync(CancellationToken cancellationToken = default)
    {
        string clientId = ClientId;
        if (string.IsNullOrWhiteSpace(clientId))
            throw new InvalidOperationException(
                "Google sign-in is not configured yet. See SETUP-AUTH.md to add your Google Desktop OAuth client ID.");

        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        string redirectUri = $"http://127.0.0.1:{port}";
        string state = Base64Url(RandomNumberGenerator.GetBytes(32));
        string verifier = Base64Url(RandomNumberGenerator.GetBytes(48));
        string challenge = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));

        string authorizationUrl = AuthEndpoint + "?" + string.Join("&", new Dictionary<string, string>
        {
            ["client_id"] = clientId,
            ["redirect_uri"] = redirectUri,
            ["response_type"] = "code",
            ["scope"] = "openid email profile",
            ["state"] = state,
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = "S256",
            ["prompt"] = "select_account"
        }.Select(pair => $"{Uri.EscapeDataString(pair.Key)}={Uri.EscapeDataString(pair.Value)}"));

        Process.Start(new ProcessStartInfo(authorizationUrl) { UseShellExecute = true });

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromMinutes(3));
        try
        {
            using TcpClient client = await listener.AcceptTcpClientAsync(timeout.Token);
            using NetworkStream stream = client.GetStream();
            using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
            string? requestLine = await reader.ReadLineAsync(timeout.Token);
            while (!string.IsNullOrEmpty(await reader.ReadLineAsync(timeout.Token))) { }

            if (string.IsNullOrWhiteSpace(requestLine) || !requestLine.StartsWith("GET ", StringComparison.Ordinal))
                throw new InvalidOperationException("Google returned an invalid sign-in response.");

            string requestTarget = requestLine.Split(' ')[1];
            Dictionary<string, string> query = ParseQuery(requestTarget);
            string pageMessage = query.ContainsKey("error")
                ? "Google sign-in was cancelled or denied. You can close this page."
                : "Google sign-in is complete. Return to SkyNex Airlines.";
            byte[] response = Encoding.UTF8.GetBytes(
                $"HTTP/1.1 200 OK\r\nContent-Type: text/html; charset=utf-8\r\nConnection: close\r\nContent-Length: {Encoding.UTF8.GetByteCount(pageMessage)}\r\n\r\n{pageMessage}");
            await stream.WriteAsync(response, timeout.Token);

            if (query.TryGetValue("error", out string? error))
                throw new InvalidOperationException($"Google sign-in did not complete: {error}.");
            if (!query.TryGetValue("state", out string? returnedState) || returnedState != state)
                throw new InvalidOperationException("Google sign-in state validation failed. Please try again.");
            if (!query.TryGetValue("code", out string? code) || string.IsNullOrWhiteSpace(code))
                throw new InvalidOperationException("Google did not return an authorization code.");

            string idToken = await ExchangeCodeAsync(clientId, code, verifier, redirectUri, cancellationToken);
            var payload = await GoogleJsonWebSignature.ValidateAsync(idToken,
                new GoogleJsonWebSignature.ValidationSettings { Audience = new[] { clientId } });

            if (payload.EmailVerified != true || string.IsNullOrWhiteSpace(payload.Email) ||
                string.IsNullOrWhiteSpace(payload.Subject))
                throw new InvalidOperationException("Google did not confirm a verified email address.");

            return new GoogleIdentity(payload.Email, payload.Name ?? payload.Email, payload.Subject);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException("Google sign-in timed out. Please try again.");
        }
        finally
        {
            listener.Stop();
        }
    }

    private static async Task<string> ExchangeCodeAsync(
        string clientId, string code, string verifier, string redirectUri,
        CancellationToken cancellationToken)
    {
        var values = new Dictionary<string, string>
        {
            ["client_id"] = clientId,
            ["code"] = code,
            ["code_verifier"] = verifier,
            ["grant_type"] = "authorization_code",
            ["redirect_uri"] = redirectUri
        };

        // Desktop OAuth credentials are public-client credentials. Google may provide
        // a client secret in its downloaded configuration; if supplied, pass it without
        // storing it in source control.
        string? clientSecret = Environment.GetEnvironmentVariable("SKYNEX_GOOGLE_CLIENT_SECRET");
        if (!string.IsNullOrWhiteSpace(clientSecret))
            values["client_secret"] = clientSecret.Trim();

        using var response = await Http.PostAsync(TokenEndpoint,
            new FormUrlEncodedContent(values), cancellationToken);
        string json = await response.Content.ReadAsStringAsync(cancellationToken);
        if (!response.IsSuccessStatusCode)
            throw new InvalidOperationException(
                "Google rejected the sign-in request. Check the OAuth client type and consent-screen configuration.");

        using var document = JsonDocument.Parse(json);
        if (!document.RootElement.TryGetProperty("id_token", out JsonElement token) ||
            string.IsNullOrWhiteSpace(token.GetString()))
            throw new InvalidOperationException("Google did not return an identity token.");
        return token.GetString()!;
    }

    private static Dictionary<string, string> ParseQuery(string requestTarget)
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        int separator = requestTarget.IndexOf('?');
        if (separator < 0)
            return result;

        foreach (string part in requestTarget[(separator + 1)..].Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] pair = part.Split('=', 2);
            string key = Uri.UnescapeDataString(pair[0].Replace('+', ' '));
            string value = pair.Length == 2
                ? Uri.UnescapeDataString(pair[1].Replace('+', ' '))
                : "";
            result[key] = value;
        }
        return result;
    }

    private static string Base64Url(byte[] value) =>
        Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

public sealed record GoogleIdentity(string Email, string FullName, string Subject);
