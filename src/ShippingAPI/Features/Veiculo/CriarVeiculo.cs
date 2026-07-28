using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using ShippingAPI.Data;
using VeiculoDomain = ShippingAPI.Domain.Veiculo;

namespace ShippingAPI.Features.Veiculo;

public record CriarVeiculoRequest(
    string Placa,
    int TipoVeiculoId
);

public class CriarVeiculoValidator : AbstractValidator<CriarVeiculoRequest>
{
    public CriarVeiculoValidator()
    {
        RuleFor(x => x.Placa)
            .NotEmpty()
            .MaximumLength(8)
            .Matches("([A-Z]{3}-?[0-9]{4}|[A-Z]{3}[0-9][A-Z][0-9]{2})")
            .WithMessage("Placa must match Mercosul format (ABC1234 or ABC1D23)");
        RuleFor(x => x.TipoVeiculoId)
            .GreaterThan(0);
    }
}

public record CriarVeiculoResponse(
    int Id,
    string Placa,
    string TipoVeiculo
);

public class CriarVeiculoEndpoint : Endpoint<CriarVeiculoRequest, CriarVeiculoResponse>
{
    public override void Configure()
    {
        Post("/api/veiculos");
        AllowAnonymous();
        Description(d => d
            .Produces<CriarVeiculoResponse>(201)
            .ProducesProblem(404)
            .ProducesProblem(409)
            .ProducesProblem(400));
    }

    public override async Task HandleAsync(CriarVeiculoRequest req, CancellationToken ct)
    {
        var db = Resolve<ShippingDbContext>();

        var tipoVeiculo = await db.TiposVeiculo.FindAsync(new object[] { req.TipoVeiculoId }, ct);
        if (tipoVeiculo is null)
        {
            await SendNotFoundAsync(ct);
            return;
        }

        var placaExists = await db.Veiculos.AnyAsync(v => v.Placa == req.Placa, ct);
        if (placaExists)
        {
            AddError("A vehicle with this plate already exists");
            await SendErrorsAsync(409, ct);
            return;
        }

        var veiculo = new VeiculoDomain
        {
            Placa = req.Placa,
            TipoVeiculoId = req.TipoVeiculoId
        };

        db.Veiculos.Add(veiculo);
        await db.SaveChangesAsync(ct);

        var response = new CriarVeiculoResponse(
            veiculo.Id,
            veiculo.Placa,
            tipoVeiculo.Nome
        );

        await SendCreatedAtAsync<ObterVeiculoPorIdEndpoint>(
            new { veiculo.Id }, response, cancellation: ct);
    }
}
