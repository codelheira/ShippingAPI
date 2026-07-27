using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using ShippingAPI.Data;

namespace ShippingAPI.Features.Carga;

public record ConfirmarCargaRequest(int Id);

public record ConfirmarCargaResponse(
    int Id,
    string Responsavel,
    string Origem,
    string Destino,
    string Status,
    DateTime DataCriacao,
    string VeiculoPlaca
);

public class ConfirmarCargaEndpoint : Endpoint<ConfirmarCargaRequest, ConfirmarCargaResponse>
{
    public override void Configure()
    {
        Patch("/api/cargas/{id}/confirmar");
        AllowAnonymous();
        Description(d => d
            .Produces<ConfirmarCargaResponse>(200)
            .ProducesProblem(404)
            .ProducesProblem(409));
    }

    public override async Task HandleAsync(ConfirmarCargaRequest req, CancellationToken ct)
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

        if (carga.StatusCargaId != 1)
        {
            AddError("Carga must be pending");
            await SendErrorsAsync(409, ct);
            return;
        }

        carga.StatusCargaId = 2; // Confirmado
        await db.SaveChangesAsync(ct);

        var response = new ConfirmarCargaResponse(
            carga.Id,
            carga.Responsavel,
            carga.Origem,
            carga.Destino,
            "Confirmado",
            carga.DataCriacao,
            carga.Veiculo.Placa
        );

        await SendOkAsync(response, ct);
    }
}
