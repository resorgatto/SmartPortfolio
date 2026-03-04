namespace CompraProgramada.Domain.Entities;

public class HistoricoAporte
{
    public int Id { get; set; }
    public int ClienteId { get; set; }
    public DateTime Data { get; set; }
    public decimal Valor { get; set; }
    public string Parcela { get; set; } = string.Empty; // "1/3", "2/3", "3/3"

    // Navigation
    public Cliente? Cliente { get; set; }
}
