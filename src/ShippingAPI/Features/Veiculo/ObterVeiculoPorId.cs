using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using ShippingAPI.Data;

namespace ShippingAPI.Features.Veiculo;

public record ObterVeiculoPorIdRequest(int Id);

public record CargaDoVeiculoResponse(
    int Id,
    string Responsavel,
    string Origem,
    string Destino,
    string Status
);

public record VeiculoDetalhadoResponse(
    int Id,
    string Placa,
    string TipoVeiculo,
    List<CargaDoVeiculoResponse> Cargas
);

public class ObterVeiculoPorIdEndpoint : Endpoint<ObterVeiculoPorIdRequest, VeiculoDetalhadoResponse>
{
    public override void Configure()
    {
        Get("/api/veiculos/{id}");
        AllowAnonymous();
        Description(d => d
            .Produces<VeiculoDetalhadoResponse>(200)
            .ProducesProblem(404));
    }

    public override async Task HandleAsync(ObterVeiculoPorIdRequest req, CancellationToken ct)
    {
        var db = Resolve<ShippingDbContext>();

        var veiculo = await db.Veiculos
            .Include(v => v.TipoVeiculo)
            .Include(v => v.Cargas)
                .ThenInclude(c => c.StatusCarga)
            .FirstOrDefaultAsync(v => v.Id == req.Id, ct);

        if (veiculo is null)
        {
            await SendNotFoundAsync(ct);
            return;
        }

        var response = new VeiculoDetalhadoResponse(
            veiculo.Id,
            veiculo.Placa,
            veiculo.TipoVeiculo.Nome,
            veiculo.Cargas.Select(c => new CargaDoVeiculoResponse(
                c.Id,
                c.Responsavel,
                c.Origem,
                c.Destino,
                c.StatusCarga.Nome
            )).ToList()
        );

        await SendOkAsync(response, ct);
    }
}
