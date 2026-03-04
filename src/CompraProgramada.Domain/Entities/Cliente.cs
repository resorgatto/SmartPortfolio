namespace CompraProgramada.Domain.Entities;

public class Cliente
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public string Cpf { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public decimal ValorMensal { get; set; }
    public bool Ativo { get; set; } = true;
    public DateTime DataAdesao { get; set; }
    public DateTime? DataSaida { get; set; }

    // Navigation properties
    public ContaGrafica? ContaGrafica { get; set; }
    public ICollection<HistoricoAporte> HistoricoAportes { get; set; } = new List<HistoricoAporte>();
    public ICollection<Distribuicao> Distribuicoes { get; set; } = new List<Distribuicao>();

    public void Desativar()
    {
        Ativo = false;
        DataSaida = DateTime.UtcNow;
    }

    public void AlterarValorMensal(decimal novoValor)
    {
        if (novoValor < 100m)
            throw new ArgumentException("O valor mensal mínimo é de R$ 100,00.");

        ValorMensal = novoValor;
    }

    public decimal CalcularValorParcela()
    {
        return Math.Round(ValorMensal / 3m, 2);
    }
}
