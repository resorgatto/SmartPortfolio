namespace CompraProgramada.Domain.Entities;

public class CustodiaItem
{
    public int Id { get; set; }
    public int ContaGraficaId { get; set; }
    public string Ticker { get; set; } = string.Empty;
    public int Quantidade { get; set; }
    public decimal PrecoMedio { get; set; }

    // Navigation
    public ContaGrafica? ContaGrafica { get; set; }

    /// <summary>
    /// Atualiza o preço médio ao receber nova compra (RN-041 a RN-044).
    /// Em caso de venda, o preço médio NÃO se altera, apenas a quantidade diminui.
    /// </summary>
    public void AdicionarQuantidade(int qtdNova, decimal precoNovo)
    {
        if (qtdNova <= 0) return;

        if (Quantidade == 0)
        {
            PrecoMedio = precoNovo;
            Quantidade = qtdNova;
        }
        else
        {
            // PM = (Qtd Anterior × PM Anterior + Qtd Nova × Preço Novo) / (Qtd Anterior + Qtd Nova)
            PrecoMedio = Math.Round(
                (Quantidade * PrecoMedio + qtdNova * precoNovo) / (Quantidade + qtdNova),
                2);
            Quantidade += qtdNova;
        }
    }

    /// <summary>
    /// Remove quantidade da custódia (venda). Preço médio NÃO se altera (RN-043).
    /// Retorna o lucro/prejuízo da operação.
    /// </summary>
    public decimal RemoverQuantidade(int qtdVenda, decimal precoVenda)
    {
        if (qtdVenda > Quantidade)
            throw new InvalidOperationException(
                $"Quantidade insuficiente de {Ticker}. Disponível: {Quantidade}, Solicitado: {qtdVenda}");

        var lucro = qtdVenda * (precoVenda - PrecoMedio);
        Quantidade -= qtdVenda;

        if (Quantidade == 0)
            PrecoMedio = 0;

        return Math.Round(lucro, 2);
    }

    /// <summary>
    /// Calcula o P/L (Profit/Loss) com base na cotação atual.
    /// </summary>
    public decimal CalcularPL(decimal cotacaoAtual)
    {
        return Math.Round((cotacaoAtual - PrecoMedio) * Quantidade, 2);
    }

    /// <summary>
    /// Calcula o valor atual da posição.
    /// </summary>
    public decimal CalcularValorAtual(decimal cotacaoAtual)
    {
        return Math.Round(cotacaoAtual * Quantidade, 2);
    }
}
