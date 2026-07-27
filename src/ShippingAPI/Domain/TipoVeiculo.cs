using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ShippingAPI.Domain;

public class TipoVeiculo
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;

    private TipoVeiculo() { } // EF Core

    public TipoVeiculo(int id, string nome)
    {
        Id = id;
        Nome = nome;
    }

    // Navigation properties
    public ICollection<Veiculo> Veiculos { get; set; } = new List<Veiculo>();

    public class Configuration : IEntityTypeConfiguration<TipoVeiculo>
    {
        public void Configure(EntityTypeBuilder<TipoVeiculo> builder)
        {
            builder.ToTable("tipo_veiculo");
            builder.HasKey(t => t.Id);

            builder.Property(t => t.Nome)
                .IsRequired()
                .HasMaxLength(50);

            builder.HasData(
                new TipoVeiculo(1, "Terrestre"),
                new TipoVeiculo(2, "Aéreo"),
                new TipoVeiculo(3, "Náutico")
            );
        }
    }
}
