namespace CompraProgramada.Domain.Entities;

public class CestaRecomendacao
{
    public int Id { get; set; }
    public string Nome { get; set; } = string.Empty;
    public bool Ativa { get; set; } = true;
    public DateTime DataCriacao { get; set; }
    public DateTime? DataDesativacao { get; set; }

    public ICollection<ItemCesta> Itens { get; set; } = new List<ItemCesta>();

    public void Validar()
    {
        if (Itens.Count != 5)
            throw new ArgumentException($"A cesta deve conter exatamente 5 ativos. Quantidade informada: {Itens.Count}.");

        var soma = Itens.Sum(i => i.Percentual);
        if (Math.Abs(soma - 100m) > 0.01m)
            throw new ArgumentException($"A soma dos percentuais deve ser exatamente 100%. Soma atual: {soma}%.");

        if (Itens.Any(i => i.Percentual <= 0))
            throw new ArgumentException("Cada percentual deve ser maior que 0%.");
    }

    public void Desativar()
    {
        Ativa = false;
        DataDesativacao = DateTime.UtcNow;
    }
}
