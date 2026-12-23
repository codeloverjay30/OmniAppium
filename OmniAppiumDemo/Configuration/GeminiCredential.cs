using System.Security.Cryptography;
using System.Text;

namespace OmniAppiumDemo.Configuration;

internal static class GeminiCredential
{
    public static HttpClient CreateClient()
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "OmniAppium", "gemini.dpapi");
        if (!File.Exists(path))
            throw new InvalidOperationException("Missing Gemini API_KEY. Run OmniAppiumDemo/Set-GeminiKey.ps1.");

        byte[] bytes = ProtectedData.Unprotect(File.ReadAllBytes(path), null, DataProtectionScope.CurrentUser);
        try
        {
            return new HttpClient(new KeyHandler(Encoding.UTF8.GetString(bytes),
                new HttpClientHandler { AllowAutoRedirect = false }));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    internal sealed class KeyHandler(string key, HttpMessageHandler inner) : DelegatingHandler(inner)
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            var uri = request.RequestUri;
            if (uri is not { Scheme: "https", Host: "generativelanguage.googleapis.com", Port: 443 } ||
                uri.UserInfo.Length != 0 || (uri.Query != "" && uri.Query != "?key="))
                throw new InvalidOperationException("Unexpected Gemini API endpoint or query.");

            request.RequestUri = new UriBuilder(uri) { Query = "" }.Uri;
            request.Headers.Add("x-goog-api-key", key);
            return base.SendAsync(request, token);
        }
    }
}
