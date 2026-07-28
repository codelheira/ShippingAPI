using System.Net;
using System.Net.Http.Json;
using FluentAssertions;

namespace ShippingAPI.Tests.Features.Veiculo;

public class ExcluirVeiculoTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ExcluirVeiculoTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task ExcluirVeiculo_NoCargas_Returns204()
    {
        // Arrange - create a veiculo without cargas
        var createRequest = new
        {
            placa = "ZZZ9999",
            tipoVeiculoId = 1
        };
        var createResponse = await _client.PostAsJsonAsync("/api/veiculos", createRequest);
        createResponse.StatusCode.Should().Be(HttpStatusCode.Created);

        var doc = System.Text.Json.JsonDocument.Parse(await createResponse.Content.ReadAsStringAsync());
        var veiculoId = doc.RootElement.GetProperty("id").GetInt32();

        // Act
        var deleteResponse = await _client.DeleteAsync($"/api/veiculos/{veiculoId}");

        // Assert
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task ExcluirVeiculo_WithCargas_Returns409()
    {
        // Act - the seeded veiculo (id=1) has a carga
        var response = await _client.DeleteAsync("/api/veiculos/1");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}
