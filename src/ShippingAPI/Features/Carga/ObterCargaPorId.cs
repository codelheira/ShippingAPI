using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using ShippingAPI.Data;

namespace ShippingAPI.Features.Carga;

public record ObterCargaPorIdRequest(int Id);

public record CargaDetalhadaResponse(
    int Id,
    string Responsavel,
    string Origem,
    string Destino,
    DateTime DataCriacao,
    string Status,
    int VeiculoId,
    string VeiculoPlaca,
    string TipoVeiculo
);

public class ObterCargaPorIdEndpoint : Endpoint<ObterCargaPorIdRequest, CargaDetalhadaResponse>
{
    public override void Configure()
    {
        Get("/api/cargas/{id}");
        AllowAnonymous();
        Description(d => d
            .Produces<CargaDetalhadaResponse>(200)
            .ProducesProblem(404));
    }

    public override async Task HandleAsync(ObterCargaPorIdRequest req, CancellationToken ct)
    {
        var db = Resolve<ShippingDbContext>();

        var carga = await db.Cargas
            .Include(c => c.Veiculo)
                .ThenInclude(v => v.TipoVeiculo)
            .Include(c => c.StatusCarga)
            .FirstOrDefaultAsync(c => c.Id == req.Id, ct);

        if (carga is null)
        {
            await SendNotFoundAsync(ct);
            return;
        }

        var response = new CargaDetalhadaResponse(
            carga.Id,
            carga.Responsavel,
            carga.Origem,
            carga.Destino,
            carga.DataCriacao,
            carga.StatusCarga.Nome,
            carga.Veiculo.Id,
            carga.Veiculo.Placa,
            carga.Veiculo.TipoVeiculo.Nome
        );

        await SendOkAsync(response, ct);
    }
}
