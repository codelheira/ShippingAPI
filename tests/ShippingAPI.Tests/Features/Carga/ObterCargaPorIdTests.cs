using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using ShippingAPI.Features.Carga;

namespace ShippingAPI.Tests.Features.Carga;

public class ObterCargaPorIdTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ObterCargaPorIdTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task ObterCargaPorId_ExistingId_Returns200()
    {
        // Act
        var response = await _client.GetAsync("/api/cargas/1");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var carga = await response.Content.ReadFromJsonAsync<CargaDetalhadaResponse>();
        carga.Should().NotBeNull();
        carga!.Id.Should().Be(1);
        carga.Responsavel.Should().Be("Teste");
        carga.Origem.Should().Be("São Paulo");
        carga.Destino.Should().Be("Rio de Janeiro");
        carga.Status.Should().Be("Pendente");
        carga.VeiculoId.Should().Be(1);
        carga.VeiculoPlaca.Should().Be("ABC1234");
        carga.TipoVeiculo.Should().Be("Terrestre");
    }

    [Fact]
    public async Task ObterCargaPorId_NonExistentId_Returns404()
    {
        // Act
        var response = await _client.GetAsync("/api/cargas/99999");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
