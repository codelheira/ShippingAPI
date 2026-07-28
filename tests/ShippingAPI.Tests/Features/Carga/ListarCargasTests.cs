using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using ShippingAPI.Shared;

namespace ShippingAPI.Tests.Features.Carga;

public class ListarCargasTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ListarCargasTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task ListarCargas_Returns200_WithItems()
    {
        // Act
        var response = await _client.GetAsync("/api/cargas");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement;

        root.GetProperty("items").GetArrayLength().Should().BeGreaterThanOrEqualTo(1);
        root.GetProperty("page").GetInt32().Should().Be(1);
        root.GetProperty("totalCount").GetInt32().Should().BeGreaterThanOrEqualTo(1);
    }

    [Fact]
    public async Task ListarCargas_WithPagination_ReturnsCorrectPage()
    {
        // Act
        var response = await _client.GetAsync("/api/cargas?page=1&pageSize=1");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var root = doc.RootElement;

        root.GetProperty("items").GetArrayLength().Should().Be(1);
        root.GetProperty("page").GetInt32().Should().Be(1);
        root.GetProperty("pageSize").GetInt32().Should().Be(1);
        root.GetProperty("totalCount").GetInt32().Should().BeGreaterThanOrEqualTo(1);
    }
}
