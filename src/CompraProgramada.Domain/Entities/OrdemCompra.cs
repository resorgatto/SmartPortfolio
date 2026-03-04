using CompraProgramada.Domain.Enums;

namespace CompraProgramada.Domain.Entities;

public class OrdemCompra
{
    public int Id { get; set; }
    public DateTime DataExecucao { get; set; }
    public decimal TotalConsolidado { get; set; }
    public StatusOrdem Status { get; set; } = StatusOrdem.PENDENTE;
    public int TotalClientes { get; set; }

    public ICollection<ItemOrdemCompra> Itens { get; set; } = new List<ItemOrdemCompra>();
    public ICollection<Distribuicao> Distribuicoes { get; set; } = new List<Distribuicao>();
}
