using System.Net;
using System.Text.Json;
using FluentAssertions;

namespace ShippingAPI.Tests.Features.Veiculo;

public class ListarVeiculosTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ListarVeiculosTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task ListarVeiculos_Returns200_WithItems()
    {
        // Act
        var response = await _client.GetAsync("/api/veiculos");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement;

        root.GetProperty("items").GetArrayLength().Should().BeGreaterThanOrEqualTo(1);
        root.GetProperty("page").GetInt32().Should().Be(1);
        root.GetProperty("totalCount").GetInt32().Should().BeGreaterThanOrEqualTo(1);
    }
}
