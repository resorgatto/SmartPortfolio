namespace CompraProgramada.Domain.Entities;

public class ItemDistribuicao
{
    public int Id { get; set; }
    public int DistribuicaoId { get; set; }
    public string Ticker { get; set; } = string.Empty;
    public int Quantidade { get; set; }
    public decimal PrecoUnitario { get; set; }
    public decimal ValorOperacao { get; set; }
    public decimal ValorIRDedoDuro { get; set; }

    // Navigation
    public Distribuicao? Distribuicao { get; set; }

    /// <summary>
    /// Calcula o IR dedo-duro: 0,005% sobre o valor da operação (RN-053).
    /// </summary>
    public static decimal CalcularIRDedoDuro(decimal valorOperacao)
    {
        return Math.Round(valorOperacao * 0.00005m, 2);
    }
}
