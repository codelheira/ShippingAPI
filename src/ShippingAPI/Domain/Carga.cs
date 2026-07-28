using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ShippingAPI.Domain;

public class Carga
{
    public int Id { get; set; }
    public string Responsavel { get; set; } = string.Empty;
    public string Origem { get; set; } = string.Empty;
    public string Destino { get; set; } = string.Empty;
    public DateTime DataCriacao { get; set; }
    public int StatusCargaId { get; set; }
    public int VeiculoId { get; set; }

    // Navigation properties
    public StatusCarga StatusCarga { get; set; } = null!;
    public Veiculo Veiculo { get; set; } = null!;

    public class Configuration : IEntityTypeConfiguration<Carga>
    {
        public void Configure(EntityTypeBuilder<Carga> builder)
        {
            builder.ToTable("carga");
            builder.HasKey(c => c.Id);

            builder.Property(c => c.Responsavel)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(c => c.Origem)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(c => c.Destino)
                .IsRequired()
                .HasMaxLength(200);

            builder.Property(c => c.DataCriacao)
                .IsRequired();

            builder.HasIndex(c => c.StatusCargaId);
            builder.HasIndex(c => c.VeiculoId);

            builder.HasOne(c => c.StatusCarga)
                .WithMany(s => s.Cargas)
                .HasForeignKey(c => c.StatusCargaId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(c => c.Veiculo)
                .WithMany(v => v.Cargas)
                .HasForeignKey(c => c.VeiculoId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
