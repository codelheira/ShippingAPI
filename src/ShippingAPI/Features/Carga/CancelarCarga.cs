using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using ShippingAPI.Data;

namespace ShippingAPI.Features.Carga;

public record CancelarCargaRequest(int Id);

public record CancelarCargaResponse(
    int Id,
    string Responsavel,
    string Origem,
    string Destino,
    string Status,
    DateTime DataCriacao,
    string VeiculoPlaca
);

public class CancelarCargaEndpoint : Endpoint<CancelarCargaRequest, CancelarCargaResponse>
{
    public override void Configure()
    {
        Patch("/api/cargas/{id}/cancelar");
        AllowAnonymous();
        Description(d => d
            .Produces<CancelarCargaResponse>(200)
            .ProducesProblem(404)
            .ProducesProblem(409));
    }

    public override async Task HandleAsync(CancelarCargaRequest req, CancellationToken ct)
    {
        var db = Resolve<ShippingDbContext>();

        var carga = await db.Cargas
            .Include(c => c.Veiculo)
            .FirstOrDefaultAsync(c => c.Id == req.Id, ct);

        if (carga is null)
        {
            await SendNotFoundAsync(ct);
            return;
        }

        if (carga.StatusCargaId == 3)
        {
            AddError("Carga is already cancelled");
            await SendErrorsAsync(409, ct);
            return;
        }

        carga.StatusCargaId = 3; // Cancelado
        await db.SaveChangesAsync(ct);

        var response = new CancelarCargaResponse(
            carga.Id,
            carga.Responsavel,
            carga.Origem,
            carga.Destino,
            "Cancelado",
            carga.DataCriacao,
            carga.Veiculo.Placa
        );

        await SendOkAsync(response, ct);
    }
}
