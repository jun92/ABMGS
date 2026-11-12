
using Xunit.Abstractions;

namespace SyncnetPlatform.Tests.TestCases;

[Collection("AspireCollection")]
public class HealthCheckTest(AspireAppFixture fixture, ITestOutputHelper output) : TestBase(fixture, output)
{
    [Fact]
    public async Task HeathCheck()
    {
        HttpResponseMessage response = await FrontendHttpClient.GetAsync("/api/healthy");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}