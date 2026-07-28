using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ShippingAPI.Data;
using CargaDomain = ShippingAPI.Domain.Carga;

namespace ShippingAPI.Features.Carga;

public record CriarCargaRequest(
    string Responsavel,
    string Origem,
    string Destino,
    int VeiculoId
);

public class CriarCargaValidator : AbstractValidator<CriarCargaRequest>
{
    public CriarCargaValidator()
    {
        RuleFor(x => x.Responsavel)
            .NotEmpty()
            .MaximumLength(200);
        RuleFor(x => x.Origem)
            .NotEmpty()
            .MaximumLength(200);
        RuleFor(x => x.Destino)
            .NotEmpty()
            .MaximumLength(200);
        RuleFor(x => x.VeiculoId)
            .GreaterThan(0);
    }
}

public record CriarCargaResponse(
    int Id,
    string Responsavel,
    string Origem,
    string Destino,
    string Status,
    DateTime DataCriacao,
    string VeiculoPlaca
);

public class CriarCargaEndpoint : Endpoint<CriarCargaRequest, CriarCargaResponse>
{
    public override void Configure()
    {
        Post("/api/cargas");
        AllowAnonymous();
        Description(d => d
            .Produces<CriarCargaResponse>(201)
            .ProducesProblem(404)
            .ProducesProblem(400));
    }

    public override async Task HandleAsync(CriarCargaRequest req, CancellationToken ct)
    {
        var db = Resolve<ShippingDbContext>();

        var veiculo = await db.Veiculos.FindAsync(new object[] { req.VeiculoId }, ct);
        if (veiculo is null)
        {
            await SendNotFoundAsync(ct);
            return;
        }

        var carga = new CargaDomain
        {
            Responsavel = req.Responsavel,
            Origem = req.Origem,
            Destino = req.Destino,
            VeiculoId = req.VeiculoId,
            StatusCargaId = 1, // Pendente
            DataCriacao = DateTime.UtcNow
        };

        db.Cargas.Add(carga);
        await db.SaveChangesAsync(ct);

        var response = new CriarCargaResponse(
            carga.Id,
            carga.Responsavel,
            carga.Origem,
            carga.Destino,
            "Pendente",
            carga.DataCriacao,
            veiculo.Placa
        );

        await SendCreatedAtAsync<ObterCargaPorIdEndpoint>(
            new { carga.Id }, response, cancellation: ct);
    }
}
