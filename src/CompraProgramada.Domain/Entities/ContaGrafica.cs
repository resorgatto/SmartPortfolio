using CompraProgramada.Domain.Enums;

namespace CompraProgramada.Domain.Entities;

public class ContaGrafica
{
    public int Id { get; set; }
    public string NumeroConta { get; set; } = string.Empty;
    public TipoConta Tipo { get; set; }
    public int? ClienteId { get; set; }
    public DateTime DataCriacao { get; set; }

    // Navigation properties
    public Cliente? Cliente { get; set; }
    public ICollection<CustodiaItem> Custodia { get; set; } = new List<CustodiaItem>();

    public static ContaGrafica CriarFilhote(int clienteId, int sequencial)
    {
        return new ContaGrafica
        {
            NumeroConta = $"FLH-{sequencial:D6}",
            Tipo = TipoConta.FILHOTE,
            ClienteId = clienteId,
            DataCriacao = DateTime.UtcNow
        };
    }

    public static ContaGrafica CriarMaster()
    {
        return new ContaGrafica
        {
            NumeroConta = "MST-000001",
            Tipo = TipoConta.MASTER,
            ClienteId = null,
            DataCriacao = DateTime.UtcNow
        };
    }
}
