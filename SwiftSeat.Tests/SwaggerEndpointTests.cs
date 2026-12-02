using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace SwiftSeat.Tests;

public sealed class SwaggerEndpointTests : IClassFixture<WebApplicationFactory<SwiftSeat.API.Program>>
{
    private readonly HttpClient _client;

    public SwaggerEndpointTests(WebApplicationFactory<SwiftSeat.API.Program> factory)
    {
        _client = factory.WithWebHostBuilder(builder =>
            builder.UseSetting("ASPNETCORE_ENVIRONMENT", "Development")).CreateClient();
    }

    [Fact]
    public async Task SwaggerUiAndDocumentAreAvailableInDevelopment()
    {
        using var uiResponse = await _client.GetAsync("/swagger/index.html", TestContext.Current.CancellationToken);
        using var documentResponse = await _client.GetAsync("/swagger/v1/swagger.json", TestContext.Current.CancellationToken);

        Assert.Equal(System.Net.HttpStatusCode.OK, uiResponse.StatusCode);
        Assert.Equal(System.Net.HttpStatusCode.OK, documentResponse.StatusCode);
        Assert.Contains("openapi", await documentResponse.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }
}
