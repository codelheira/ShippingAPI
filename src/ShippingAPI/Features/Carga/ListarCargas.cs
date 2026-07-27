using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ShippingAPI.Data;
using ShippingAPI.Shared;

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

public class ListarCargasEndpoint : Endpoint<ListarCargasRequest, PagedList<CargaItemResponse>>
{
    public override void Configure()
    {
        Get("/api/cargas");
        AllowAnonymous();
        Description(d => d
            .Produces<PagedList<CargaItemResponse>>(200)
            .ProducesProblem(400));
    }

    public override async Task HandleAsync(ListarCargasRequest req, CancellationToken ct)
    {
        var db = Resolve<ShippingDbContext>();

        var query = db.Cargas
            .Include(c => c.Veiculo)
            .Include(c => c.StatusCarga)
            .OrderByDescending(c => c.DataCriacao)
            .Select(c => new CargaItemResponse(
                c.Id,
                c.Responsavel,
                c.Origem,
                c.Destino,
                c.StatusCarga.Nome,
                c.DataCriacao,
                c.Veiculo.Placa
            ));

        var result = await PagedList<CargaItemResponse>.CreateAsync(query, req.Page, req.PageSize, ct);

        await SendOkAsync(result, ct);
    }
}
