using Azure.Core.Pipeline;
using Azure.Storage;
using Azure.Storage.Blobs;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace Adliance.AzureBlobSimulator.Tests.Controllers;

public abstract class ControllerTestBase : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    protected readonly WebApplicationFactory<Program> Factory;
    protected readonly BlobServiceClient BlobServiceClient;
    protected readonly string TestStoragePath;
    protected readonly string StorageAccountName;
    protected readonly string StorageAccountKey;
    protected readonly Uri AccountUri;

    protected ControllerTestBase(WebApplicationFactory<Program> factory)
    {
        TestStoragePath = Path.Combine("./unittests_storage", Guid.NewGuid().ToString());
        StorageAccountName = "devstoreaccount1";
        StorageAccountKey = "Eby8vdM02xNOcqFlqUwJPLlmEtlCDXJ1OUzFT50uSRZ6IFsuFq2UVErCz4I6tq/K1SZFPTOtr/KBHBeksoGMGw==";

        Factory = factory.WithWebHostBuilder(builder =>
        {
            // Port 0 picks a free port, so test classes running in parallel don't collide.
            builder.UseUrls("http://127.0.0.1:0");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.Sources.Clear();
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Storage:LocalPath"] = TestStoragePath,
                    ["Storage:Accounts:0:Name"] = StorageAccountName,
                    ["Storage:Accounts:0:Key"] = StorageAccountKey
                });
            });
        });

        // Use a real Kestrel server instead of the in-memory TestServer. TestServer does not populate
        // IHttpRequestFeature.RawTarget, which Shared Key authentication needs to see the path exactly as the
        // client encoded it (e.g. "%2C" vs. ","), so blobs with special characters would always fail to authenticate.
        Factory.UseKestrel();

        var httpClient = Factory.CreateClient();
        var options = new BlobClientOptions
        {
            Transport = new HttpClientTransport(httpClient)
        };

        // Kestrel listens on an IP address, so the SDK uses path-style URLs (account name as first path segment),
        // just like it does for the storage emulator.
        AccountUri = new Uri(httpClient.BaseAddress!, $"{StorageAccountName}/");

        var credential = new StorageSharedKeyCredential(StorageAccountName, StorageAccountKey);
        BlobServiceClient = new BlobServiceClient(AccountUri, credential, options);

        Directory.CreateDirectory(TestStoragePath);
    }

    public virtual void Dispose()
    {
        Factory.Dispose();
        if (Directory.Exists(TestStoragePath)) Directory.Delete(TestStoragePath, true);
    }
}
