using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ShippingAPI.Data;

namespace ShippingAPI.Features.Veiculo;

public record ListarVeiculosRequest(
    int Page = 1,
    int PageSize = 10
);

public class ListarVeiculosValidator : AbstractValidator<ListarVeiculosRequest>
{
    public ListarVeiculosValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThan(0);
        RuleFor(x => x.PageSize)
            .GreaterThan(0);
    }
}

public record VeiculoItemResponse(
    int Id,
    string Placa,
    string TipoVeiculo
);

public class ListarVeiculosEndpoint : Endpoint<ListarVeiculosRequest, List<VeiculoItemResponse>>
{
    public override void Configure()
    {
        Get("/api/veiculos");
        AllowAnonymous();
        Description(d => d
            .Produces<List<VeiculoItemResponse>>(200)
            .ProducesProblem(400));
    }

    public override async Task HandleAsync(ListarVeiculosRequest req, CancellationToken ct)
    {
        var db = Resolve<ShippingDbContext>();

        var veiculos = await db.Veiculos
            .Include(v => v.TipoVeiculo)
            .OrderBy(v => v.Id)
            .Skip((req.Page - 1) * req.PageSize)
            .Take(req.PageSize)
            .ToListAsync(ct);

        var response = veiculos.Select(v => new VeiculoItemResponse(
            v.Id,
            v.Placa,
            v.TipoVeiculo.Nome
        )).ToList();

        await SendOkAsync(response, ct);
    }
}
