using System.Net.Http.Headers;

namespace BlazorWindowsAuthDemo;

public sealed class BackendApiClient(HttpClient httpClient, IConfiguration configuration)
{
    private const string BaseUrlKey = "BackendApi:BaseUrl";
    private const string BearerTokenKey = "BackendApi:BearerToken";

    public async Task<BackendApiResult> GetHealthAsync(
        CancellationToken cancellationToken = default)
    {
        var configuredBaseUrl = configuration[BaseUrlKey];
        if (!Uri.TryCreate(configuredBaseUrl, UriKind.Absolute, out var baseUri) ||
            baseUri.Scheme != Uri.UriSchemeHttps)
        {
            return BackendApiResult.Failure(
                $"Configure {BaseUrlKey} as an absolute HTTPS URL.");
        }

        var bearerToken = configuration[BearerTokenKey];
        if (string.IsNullOrWhiteSpace(bearerToken))
        {
            return BackendApiResult.Failure(
                $"Configure {BearerTokenKey} with a service-to-service bearer token.");
        }

        var baseUrl = configuredBaseUrl.EndsWith("/", StringComparison.Ordinal)
            ? configuredBaseUrl
            : $"{configuredBaseUrl}/";
        var healthUri = new Uri(new Uri(baseUrl), "health");
        using var request = new HttpRequestMessage(HttpMethod.Get, healthUri);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);

        try
        {
            using var response = await httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return BackendApiResult.Failure(
                    $"Backend API returned {(int)response.StatusCode} {response.ReasonPhrase}.");
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken);
            return BackendApiResult.Success(body);
        }
        catch (HttpRequestException)
        {
            return BackendApiResult.Failure(
                "Could not connect to the backend API. Check its DNS name, HTTPS certificate, and availability.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return BackendApiResult.Failure("The backend API request timed out.");
        }
    }
}

public sealed record BackendApiResult(bool IsSuccess, string Message, string? ResponseBody = null)
{
    public static BackendApiResult Success(string body) =>
        new(true, "Backend API responded successfully.", body);

    public static BackendApiResult Failure(string message) =>
        new(false, message);
}
