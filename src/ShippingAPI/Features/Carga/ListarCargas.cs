using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ShippingAPI.Data;

namespace ShippingAPI.Features.Carga;

public record ListarCargasRequest(
    int Page = 1,
    int PageSize = 10
);

public class ListarCargasValidator : AbstractValidator<ListarCargasRequest>
{
    public ListarCargasValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThan(0);
        RuleFor(x => x.PageSize)
            .GreaterThan(0);
    }
}

public record CargaItemResponse(
    int Id,
    string Responsavel,
    string Origem,
    string Destino,
    string Status,
    DateTime DataCriacao,
    string VeiculoPlaca
);

public class ListarCargasEndpoint : Endpoint<ListarCargasRequest, List<CargaItemResponse>>
{
    public override void Configure()
    {
        Get("/api/cargas");
        AllowAnonymous();
        Description(d => d
            .Produces<List<CargaItemResponse>>(200)
            .ProducesProblem(400));
    }

    public override async Task HandleAsync(ListarCargasRequest req, CancellationToken ct)
    {
        var db = Resolve<ShippingDbContext>();

        var cargas = await db.Cargas
            .Include(c => c.Veiculo)
            .Include(c => c.StatusCarga)
            .OrderByDescending(c => c.DataCriacao)
            .Skip((req.Page - 1) * req.PageSize)
            .Take(req.PageSize)
            .ToListAsync(ct);

        var response = cargas.Select(c => new CargaItemResponse(
            c.Id,
            c.Responsavel,
            c.Origem,
            c.Destino,
            c.StatusCarga.Nome,
            c.DataCriacao,
            c.Veiculo.Placa
        )).ToList();

        await SendOkAsync(response, ct);
    }
}
