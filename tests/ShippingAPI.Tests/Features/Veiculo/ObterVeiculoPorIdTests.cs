using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using ShippingAPI.Features.Veiculo;

namespace ShippingAPI.Tests.Features.Veiculo;

public class ObterVeiculoPorIdTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ObterVeiculoPorIdTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task ObterVeiculoPorId_ExistingId_Returns200()
    {
        // Act
        var response = await _client.GetAsync("/api/veiculos/1");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var veiculo = await response.Content.ReadFromJsonAsync<VeiculoDetalhadoResponse>();
        veiculo.Should().NotBeNull();
        veiculo!.Id.Should().Be(1);
        veiculo.Placa.Should().Be("ABC1234");
        veiculo.TipoVeiculo.Should().Be("Terrestre");
        veiculo.Cargas.Should().NotBeEmpty();
        veiculo.Cargas.Should().Contain(c => c.Id == 1 && c.Status == "Pendente");
    }

    [Fact]
    public async Task ObterVeiculoPorId_NonExistentId_Returns404()
    {
        // Act
        var response = await _client.GetAsync("/api/veiculos/99999");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
