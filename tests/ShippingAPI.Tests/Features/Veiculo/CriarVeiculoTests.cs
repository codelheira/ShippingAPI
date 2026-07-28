using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using ShippingAPI.Features.Veiculo;

namespace ShippingAPI.Tests.Features.Veiculo;

public class CriarVeiculoTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public CriarVeiculoTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CriarVeiculo_ValidRequest_Returns201()
    {
        // Arrange
        var request = new
        {
            placa = "XYZ5678",
            tipoVeiculoId = 2 // Aéreo
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/veiculos", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var veiculo = await response.Content.ReadFromJsonAsync<CriarVeiculoResponse>();
        veiculo.Should().NotBeNull();
        veiculo!.Id.Should().BeGreaterThan(0);
        veiculo.Placa.Should().Be("XYZ5678");
        veiculo.TipoVeiculo.Should().Be("Aéreo");
    }

    [Fact]
    public async Task CriarVeiculo_DuplicatePlaca_Returns409()
    {
        // Arrange - same placa as seeded veiculo
        var request = new
        {
            placa = "ABC1234",
            tipoVeiculoId = 1
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/veiculos", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}
