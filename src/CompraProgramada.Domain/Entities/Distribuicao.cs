namespace CompraProgramada.Domain.Entities;

public class Distribuicao
{
    public int Id { get; set; }
    public int OrdemCompraId { get; set; }
    public int ClienteId { get; set; }
    public DateTime DataDistribuicao { get; set; }

    // Navigation
    public OrdemCompra? OrdemCompra { get; set; }
    public Cliente? Cliente { get; set; }
    public ICollection<ItemDistribuicao> Itens { get; set; } = new List<ItemDistribuicao>();
}
