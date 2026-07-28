using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ShippingAPI.Data;
using ShippingAPI.Domain;

namespace ShippingAPI.Tests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove the existing DbContext registration (SQL Server)
            var descriptor = services.SingleOrDefault(d =>
                d.ServiceType == typeof(DbContextOptions<ShippingDbContext>));
            if (descriptor is not null)
                services.Remove(descriptor);

            // Add InMemory database with unique name per factory instance
            var dbName = $"TestDb_{Guid.NewGuid():N}";
            services.AddDbContext<ShippingDbContext>(options =>
                options.UseInMemoryDatabase(dbName));

            // Build service provider
            var sp = services.BuildServiceProvider();

            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ShippingDbContext>();
            db.Database.EnsureCreated();
            SeedData(db);
        });
    }

    private static void SeedData(ShippingDbContext db)
    {
        // Seed TipoVeiculo
        if (!db.TiposVeiculo.Any())
        {
            db.TiposVeiculo.AddRange(
                new TipoVeiculo(1, "Terrestre"),
                new TipoVeiculo(2, "Aéreo"),
                new TipoVeiculo(3, "Náutico")
            );
        }

        // Seed StatusCarga
        if (!db.StatusCargas.Any())
        {
            db.StatusCargas.AddRange(
                new StatusCarga(1, "Pendente"),
                new StatusCarga(2, "Confirmado"),
                new StatusCarga(3, "Cancelado")
            );
        }

        db.SaveChanges();

        // Seed a Veiculo
        if (!db.Veiculos.Any())
        {
            db.Veiculos.Add(new Veiculo
            {
                Id = 1,
                Placa = "ABC1234",
                TipoVeiculoId = 1 // Terrestre
            });
        }

        // Seed a Carga
        if (!db.Cargas.Any())
        {
            db.Cargas.Add(new Carga
            {
                Id = 1,
                Responsavel = "Teste",
                Origem = "São Paulo",
                Destino = "Rio de Janeiro",
                StatusCargaId = 1, // Pendente
                VeiculoId = 1,
                DataCriacao = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            });
        }

        db.SaveChanges();
    }
}
