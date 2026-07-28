using System.Net;
using System.Net.Http.Json;
using System.Text;
using FluentAssertions;

namespace ShippingAPI.Tests.Features.Carga;

public class ConfirmarCargaTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ConfirmarCargaTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    private async Task<int> CriarCargaPendente()
    {
        var request = new
        {
            responsavel = "Teste Confirmar",
            origem = "SP",
            destino = "RJ",
            veiculoId = 1
        };
        var response = await _client.PostAsJsonAsync("/api/cargas", request);
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return doc.RootElement.GetProperty("id").GetInt32();
    }

    [Fact]
    public async Task ConfirmarCarga_PendingCarga_Returns200()
    {
        // Arrange
        var cargaId = await CriarCargaPendente();

        // Act
        var request = new HttpRequestMessage(HttpMethod.Patch, $"/api/cargas/{cargaId}/confirmar")
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        };
        var response = await _client.SendAsync(request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        doc.RootElement.GetProperty("status").GetString().Should().Be("Confirmado");
    }

    [Fact]
    public async Task ConfirmarCarga_AlreadyConfirmed_Returns409()
    {
        // Arrange
        var cargaId = await CriarCargaPendente();

        // First confirm
        var firstRequest = new HttpRequestMessage(HttpMethod.Patch, $"/api/cargas/{cargaId}/confirmar")
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        };
        var firstResponse = await _client.SendAsync(firstRequest);
        firstResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        // Act - second confirm
        var secondRequest = new HttpRequestMessage(HttpMethod.Patch, $"/api/cargas/{cargaId}/confirmar")
        {
            Content = new StringContent("{}", Encoding.UTF8, "application/json")
        };
        var secondResponse = await _client.SendAsync(secondRequest);

        // Assert
        secondResponse.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}
