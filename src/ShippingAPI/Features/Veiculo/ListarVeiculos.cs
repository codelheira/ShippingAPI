using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ShippingAPI.Data;
using ShippingAPI.Shared;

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

public class ListarVeiculosEndpoint : Endpoint<ListarVeiculosRequest, PagedList<VeiculoItemResponse>>
{
    public override void Configure()
    {
        Get("/api/veiculos");
        AllowAnonymous();
        Description(d => d
            .Produces<PagedList<VeiculoItemResponse>>(200)
            .ProducesProblem(400));
    }

    public override async Task HandleAsync(ListarVeiculosRequest req, CancellationToken ct)
    {
        var db = Resolve<ShippingDbContext>();

        var query = db.Veiculos
            .Include(v => v.TipoVeiculo)
            .OrderBy(v => v.Id)
            .Select(v => new VeiculoItemResponse(
                v.Id,
                v.Placa,
                v.TipoVeiculo.Nome
            ));

        var result = await PagedList<VeiculoItemResponse>.CreateAsync(query, req.Page, req.PageSize, ct);

        await SendOkAsync(result, ct);
    }
}
