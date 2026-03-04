using CompraProgramada.Domain.Entities;
using CompraProgramada.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CompraProgramada.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Cliente> Clientes => Set<Cliente>();
    public DbSet<ContaGrafica> ContasGraficas => Set<ContaGrafica>();
    public DbSet<CestaRecomendacao> Cestas => Set<CestaRecomendacao>();
    public DbSet<ItemCesta> ItensCesta => Set<ItemCesta>();
    public DbSet<CustodiaItem> CustodiaItens => Set<CustodiaItem>();
    public DbSet<OrdemCompra> OrdensCompra => Set<OrdemCompra>();
    public DbSet<ItemOrdemCompra> ItensOrdemCompra => Set<ItemOrdemCompra>();
    public DbSet<Distribuicao> Distribuicoes => Set<Distribuicao>();
    public DbSet<ItemDistribuicao> ItensDistribuicao => Set<ItemDistribuicao>();
    public DbSet<HistoricoAporte> HistoricoAportes => Set<HistoricoAporte>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Cliente
        modelBuilder.Entity<Cliente>(entity =>
        {
            entity.ToTable("clientes");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Cpf).IsUnique();
            entity.Property(e => e.Nome).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Cpf).HasMaxLength(11).IsRequired();
            entity.Property(e => e.Email).HasMaxLength(200).IsRequired();
            entity.Property(e => e.ValorMensal).HasColumnType("decimal(18,2)");
        });

        // ContaGrafica
        modelBuilder.Entity<ContaGrafica>(entity =>
        {
            entity.ToTable("contas_graficas");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.NumeroConta).IsUnique();
            entity.Property(e => e.NumeroConta).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Tipo).HasConversion<string>().HasMaxLength(10);

            entity.HasOne(e => e.Cliente)
                  .WithOne(c => c.ContaGrafica)
                  .HasForeignKey<ContaGrafica>(e => e.ClienteId)
                  .IsRequired(false);
        });

        // CestaRecomendacao
        modelBuilder.Entity<CestaRecomendacao>(entity =>
        {
            entity.ToTable("cestas_recomendacao");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Nome).HasMaxLength(100).IsRequired();
        });

        // ItemCesta
        modelBuilder.Entity<ItemCesta>(entity =>
        {
            entity.ToTable("itens_cesta");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Ticker).HasMaxLength(12).IsRequired();
            entity.Property(e => e.Percentual).HasColumnType("decimal(5,2)");

            entity.HasOne(e => e.CestaRecomendacao)
                  .WithMany(c => c.Itens)
                  .HasForeignKey(e => e.CestaRecomendacaoId);
        });

        // CustodiaItem
        modelBuilder.Entity<CustodiaItem>(entity =>
        {
            entity.ToTable("custodia_itens");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Ticker).HasMaxLength(12).IsRequired();
            entity.Property(e => e.PrecoMedio).HasColumnType("decimal(18,2)");

            entity.HasOne(e => e.ContaGrafica)
                  .WithMany(c => c.Custodia)
                  .HasForeignKey(e => e.ContaGraficaId);

            entity.HasIndex(e => new { e.ContaGraficaId, e.Ticker }).IsUnique();
        });

        // OrdemCompra
        modelBuilder.Entity<OrdemCompra>(entity =>
        {
            entity.ToTable("ordens_compra");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.TotalConsolidado).HasColumnType("decimal(18,2)");
            entity.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);
            entity.HasIndex(e => e.DataExecucao);
        });

        // ItemOrdemCompra
        modelBuilder.Entity<ItemOrdemCompra>(entity =>
        {
            entity.ToTable("itens_ordem_compra");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Ticker).HasMaxLength(12).IsRequired();
            entity.Property(e => e.PrecoUnitario).HasColumnType("decimal(18,2)");
            entity.Property(e => e.ValorTotal).HasColumnType("decimal(18,2)");

            entity.HasOne(e => e.OrdemCompra)
                  .WithMany(o => o.Itens)
                  .HasForeignKey(e => e.OrdemCompraId);
        });

        // Distribuicao
        modelBuilder.Entity<Distribuicao>(entity =>
        {
            entity.ToTable("distribuicoes");
            entity.HasKey(e => e.Id);

            entity.HasOne(e => e.OrdemCompra)
                  .WithMany(o => o.Distribuicoes)
                  .HasForeignKey(e => e.OrdemCompraId);

            entity.HasOne(e => e.Cliente)
                  .WithMany(c => c.Distribuicoes)
                  .HasForeignKey(e => e.ClienteId);
        });

        // ItemDistribuicao
        modelBuilder.Entity<ItemDistribuicao>(entity =>
        {
            entity.ToTable("itens_distribuicao");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Ticker).HasMaxLength(12).IsRequired();
            entity.Property(e => e.PrecoUnitario).HasColumnType("decimal(18,2)");
            entity.Property(e => e.ValorOperacao).HasColumnType("decimal(18,2)");
            entity.Property(e => e.ValorIRDedoDuro).HasColumnType("decimal(18,4)");

            entity.HasOne(e => e.Distribuicao)
                  .WithMany(d => d.Itens)
                  .HasForeignKey(e => e.DistribuicaoId);
        });

        // HistoricoAporte
        modelBuilder.Entity<HistoricoAporte>(entity =>
        {
            entity.ToTable("historico_aportes");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Valor).HasColumnType("decimal(18,2)");
            entity.Property(e => e.Parcela).HasMaxLength(10);

            entity.HasOne(e => e.Cliente)
                  .WithMany(c => c.HistoricoAportes)
                  .HasForeignKey(e => e.ClienteId);
        });

        // Seed: Conta Master
        modelBuilder.Entity<ContaGrafica>().HasData(new ContaGrafica
        {
            Id = 1,
            NumeroConta = "MST-000001",
            Tipo = TipoConta.MASTER,
            ClienteId = null,
            DataCriacao = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        });
    }
}
