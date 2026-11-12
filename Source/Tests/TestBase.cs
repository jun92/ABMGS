using Xunit.Abstractions;

namespace SyncnetPlatform.Tests;

[Collection("AspireCollection")]
public abstract partial class TestBase(AspireAppFixture fixture, ITestOutputHelper output) : IAsyncLifetime
{
    //private readonly AspireAppFixture _appFixture = fixture;
    protected readonly ITestOutputHelper Output = output;
    private readonly Random _random = new Random();
    protected HttpClient FrontendHttpClient = null!;
    private readonly CancellationTokenSource _defaultTimeoutToken = new CancellationTokenSource(TimeSpan.FromSeconds(100000));

    public async Task InitializeAsync()
    {
        FrontendHttpClient = await fixture.CreateHttpClientToFrontEnd("orleans-frontend");
    }
    public Task DisposeAsync()
    {
        FrontendHttpClient?.Dispose();
        return Task.CompletedTask;
    }
}


