using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using ShippingAPI.Data;

namespace ShippingAPI.Features.Veiculo;

public record ExcluirVeiculoRequest(int Id);

public class ExcluirVeiculoEndpoint : Endpoint<ExcluirVeiculoRequest>
{
    public override void Configure()
    {
        Delete("/api/veiculos/{id}");
        AllowAnonymous();
        Description(d => d
            .Produces(204)
            .ProducesProblem(404)
            .ProducesProblem(409));
    }

    public override async Task HandleAsync(ExcluirVeiculoRequest req, CancellationToken ct)
    {
        var db = Resolve<ShippingDbContext>();

        var veiculo = await db.Veiculos
            .Include(v => v.Cargas)
            .FirstOrDefaultAsync(v => v.Id == req.Id, ct);

        if (veiculo is null)
        {
            await SendNotFoundAsync(ct);
            return;
        }

        if (veiculo.Cargas.Any())
        {
            AddError("Cannot delete vehicle with associated cargas");
            await SendErrorsAsync(409, ct);
            return;
        }

        db.Veiculos.Remove(veiculo);
        await db.SaveChangesAsync(ct);

        await SendNoContentAsync(ct);
    }
}
