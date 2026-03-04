namespace CompraProgramada.Domain.Entities;

public class ItemOrdemCompra
{
    public int Id { get; set; }
    public int OrdemCompraId { get; set; }
    public string Ticker { get; set; } = string.Empty;
    public int QtdLotePadrao { get; set; }
    public int QtdFracionario { get; set; }
    public decimal PrecoUnitario { get; set; }
    public decimal ValorTotal { get; set; }

    // Navigation
    public OrdemCompra? OrdemCompra { get; set; }

    public int QuantidadeTotal => (QtdLotePadrao * 100) + QtdFracionario;

    /// <summary>
    /// Separa a quantidade total em lote padrão (múltiplos de 100) e fracionário (1-99).
    /// RN-031 a RN-033.
    /// </summary>
    public static (int lotePadrao, int fracionario) SepararLoteFracionario(int quantidadeTotal)
    {
        int lotes = quantidadeTotal / 100;
        int fracionario = quantidadeTotal % 100;
        return (lotes, fracionario);
    }

    /// <summary>
    /// Retorna o ticker do mercado fracionário (ex: PETR4 → PETR4F).
    /// </summary>
    public string TickerFracionario => Ticker + "F";
}
