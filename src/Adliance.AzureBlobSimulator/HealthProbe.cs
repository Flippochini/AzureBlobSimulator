namespace Adliance.AzureBlobSimulator;

public abstract class HealthProbe
{
    private static readonly HttpClient Http = new()
        { Timeout = TimeSpan.FromSeconds(3) };

    public static async Task<int> RunAsync()
    {
        var url = Environment.GetEnvironmentVariable("ASPNETCORE_URLS")
            ?.Split([';', ','], StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault();

        // Support ASPNETCORE_URLS with `+` or `*` as host listening on all interfaces
        url = url?.Replace("/+:", "/localhost:");
        url = url?.Replace("/*:", "/localhost:");

        if (url == null)
        {
            var port = Environment.GetEnvironmentVariable("ASPNETCORE_HTTP_PORTS")
                ?.Split([';', ','], StringSplitOptions.RemoveEmptyEntries)
                .FirstOrDefault() ?? "80";

            url = $"http://localhost:{port}";
        }

        Console.WriteLine($"Calling health check at {url}");

        try
        {
            using var resp = await Http.GetAsync($"{url}/health");
            return resp.IsSuccessStatusCode ? 0 : 1;
        }
        catch
        {
            return 1;
        }
    }
}
