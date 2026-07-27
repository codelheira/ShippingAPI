using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ShippingAPI.Domain;

public class Veiculo
{
    public int Id { get; set; }
    public string Placa { get; set; } = string.Empty;
    public int TipoVeiculoId { get; set; }

    // Navigation properties
    public TipoVeiculo TipoVeiculo { get; set; } = null!;
    public ICollection<Carga> Cargas { get; set; } = new List<Carga>();

    public class Configuration : IEntityTypeConfiguration<Veiculo>
    {
        public void Configure(EntityTypeBuilder<Veiculo> builder)
        {
            builder.ToTable("veiculo");
            builder.HasKey(v => v.Id);

            builder.Property(v => v.Placa)
                .IsRequired()
                .HasMaxLength(8);

            builder.HasIndex(v => v.TipoVeiculoId);

            builder.HasOne(v => v.TipoVeiculo)
                .WithMany(t => t.Veiculos)
                .HasForeignKey(v => v.TipoVeiculoId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
