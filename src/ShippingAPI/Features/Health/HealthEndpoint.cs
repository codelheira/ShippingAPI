using FastEndpoints;
using ShippingAPI.Data;

namespace ShippingAPI.Features.Health;

public class HealthEndpoint : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/healthz");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        await SendOkAsync(
            new { status = "Healthy", timestamp = DateTime.UtcNow },
            ct);
    }
}

public class HealthDbEndpoint : EndpointWithoutRequest
{
    public override void Configure()
    {
        Get("/healthz/db");
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        try
        {
            var dbContext = Resolve<ShippingDbContext>();
            var canConnect = await dbContext.Database.CanConnectAsync(ct);

            if (canConnect)
            {
                await SendOkAsync(
                    new { status = "Healthy", timestamp = DateTime.UtcNow },
                    ct);
            }
            else
            {
                await SendAsync(
                    new { status = "Unhealthy", timestamp = DateTime.UtcNow },
                    503,
                    ct);
            }
        }
        catch
        {
            await SendAsync(
                new { status = "Unhealthy", timestamp = DateTime.UtcNow },
                503,
                ct);
        }
    }
}
