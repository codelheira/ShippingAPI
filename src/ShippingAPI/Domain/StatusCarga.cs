using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ShippingAPI.Domain;

public class StatusCarga
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;

    private StatusCarga() { } // EF Core

    public StatusCarga(int id, string nome)
    {
        Id = id;
        Nome = nome;
    }

    // Navigation properties
    public ICollection<Carga> Cargas { get; set; } = new List<Carga>();

    public class Configuration : IEntityTypeConfiguration<StatusCarga>
    {
        public void Configure(EntityTypeBuilder<StatusCarga> builder)
        {
            builder.ToTable("status_carga");
            builder.HasKey(s => s.Id);

            builder.Property(s => s.Nome)
                .IsRequired()
                .HasMaxLength(50);

            builder.HasData(
                new StatusCarga(1, "Pendente"),
                new StatusCarga(2, "Confirmado"),
                new StatusCarga(3, "Cancelado")
            );
        }
    }
}
