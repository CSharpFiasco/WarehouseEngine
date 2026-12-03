using System.Net;
using WarehouseEngine.Api.Integration.Tests.Factories;
using Xunit;

namespace WarehouseEngine.Api.Integration.Tests;

public class ReadinessEndpointTests(WarehouseEngineFactory factory)
{
    [Fact]
    public async Task ReadinessEndpoint_GET_DatabaseAvailable_ReturnsOk()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health/ready", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
