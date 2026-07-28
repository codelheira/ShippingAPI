using Microsoft.EntityFrameworkCore;
using ShippingAPI.Domain;

namespace ShippingAPI.Data;

public class ShippingDbContext : DbContext
{
    public ShippingDbContext(DbContextOptions<ShippingDbContext> options)
        : base(options)
    {
    }

    public DbSet<Carga> Cargas => Set<Carga>();
    public DbSet<Veiculo> Veiculos => Set<Veiculo>();
    public DbSet<StatusCarga> StatusCargas => Set<StatusCarga>();
    public DbSet<TipoVeiculo> TiposVeiculo => Set<TipoVeiculo>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ShippingDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
