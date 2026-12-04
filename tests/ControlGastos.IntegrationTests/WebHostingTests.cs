using System.Net;

namespace ControlGastos.IntegrationTests;

[Collection(nameof(ApiCollection))]
public sealed class WebHostingTests(ApiFixture fixture)
{
    [Theory]
    [InlineData("/api")]
    [InlineData("/api/does-not-exist")]
    [InlineData("/api/health/extra")]
    public async Task Unknown_api_routes_return_404_instead_of_the_web_page(string path)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = fixture.CreateClient();

        var response = await client.GetAsync(path, cancellationToken);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        Assert.DoesNotContain(ApiFixture.WebPageMarker, body);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/some/page")]
    public async Task Other_routes_return_the_web_page(string path)
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        using var client = fixture.CreateClient();

        var response = await client.GetAsync(path, cancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        Assert.Contains(ApiFixture.WebPageMarker, body);
    }
}
