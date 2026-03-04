using System.Text;
using CompraProgramada.Domain.Entities;
using CompraProgramada.Domain.Interfaces;

namespace CompraProgramada.Infrastructure.Services;

/// <summary>
/// Parser do arquivo COTAHIST da B3.
/// Layout posicional com 245 caracteres por linha.
/// Preços com 2 casas decimais implícitas (dividir por 100).
/// </summary>
public class CotahistParser : ICotahistParser
{
    public IEnumerable<CotacaoB3> ParseArquivo(string caminhoArquivo)
    {
        // Registrar encoding ISO-8859-1
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var encoding = Encoding.GetEncoding("ISO-8859-1");

        var cotacoes = new List<CotacaoB3>();

        foreach (var linha in File.ReadLines(caminhoArquivo, encoding))
        {
            if (linha.Length < 188)
                continue;

            var tipoRegistro = linha.Substring(0, 2);
            if (tipoRegistro != "01")
                continue;

            var tipoMercado = int.Parse(linha.Substring(24, 3).Trim());

            // Filtrar apenas mercado à vista (010) e fracionário (020)
            if (tipoMercado != 10 && tipoMercado != 20)
                continue;

            var codigoBDI = linha.Substring(10, 2).Trim();

            // Filtrar apenas lote padrão (02) e fracionário (96)
            if (codigoBDI != "02" && codigoBDI != "96")
                continue;

            var cotacao = new CotacaoB3
            {
                DataPregao = DateTime.ParseExact(
                    linha.Substring(2, 8), "yyyyMMdd",
                    System.Globalization.CultureInfo.InvariantCulture),
                CodigoBDI = codigoBDI,
                Ticker = linha.Substring(12, 12).Trim(),
                TipoMercado = tipoMercado,
                NomeEmpresa = linha.Substring(27, 12).Trim(),
                PrecoAbertura = ParsePreco(linha.Substring(56, 13)),
                PrecoMaximo = ParsePreco(linha.Substring(69, 13)),
                PrecoMinimo = ParsePreco(linha.Substring(82, 13)),
                PrecoMedio = ParsePreco(linha.Substring(95, 13)),
                PrecoFechamento = ParsePreco(linha.Substring(108, 13)),
                QuantidadeNegociada = long.Parse(linha.Substring(152, 18).Trim()),
                VolumeNegociado = ParsePreco(linha.Substring(170, 18))
            };

            cotacoes.Add(cotacao);
        }

        return cotacoes;
    }

    /// <summary>
    /// Obtém a cotação de fechamento mais recente de um ticker específico.
    /// Busca na pasta cotacoes/ o arquivo mais recente.
    /// </summary>
    public CotacaoB3? ObterCotacaoFechamento(string pastaCotacoes, string ticker)
    {
        if (!Directory.Exists(pastaCotacoes))
            return null;

        var arquivos = Directory.GetFiles(pastaCotacoes, "COTAHIST_D*.TXT")
            .OrderByDescending(f => f)
            .ToList();

        foreach (var arquivo in arquivos)
        {
            var cotacoes = ParseArquivo(arquivo);
            var cotacao = cotacoes
                .Where(c => c.Ticker.Equals(ticker, StringComparison.OrdinalIgnoreCase))
                .Where(c => c.TipoMercado == 10) // Mercado à vista
                .FirstOrDefault();

            if (cotacao != null)
                return cotacao;
        }

        return null;
    }

    /// <summary>
    /// Obtém as cotações de fechamento para múltiplos tickers de uma vez.
    /// Otimizado para evitar múltiplas leituras do mesmo arquivo.
    /// </summary>
    public Dictionary<string, decimal> ObterCotacoesFechamento(string pastaCotacoes, IEnumerable<string> tickers)
    {
        var resultado = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
        var tickersSet = new HashSet<string>(tickers, StringComparer.OrdinalIgnoreCase);

        if (!Directory.Exists(pastaCotacoes))
            return resultado;

        var arquivos = Directory.GetFiles(pastaCotacoes, "COTAHIST_D*.TXT")
            .OrderByDescending(f => f)
            .ToList();

        foreach (var arquivo in arquivos)
        {
            if (tickersSet.Count == 0)
                break;

            var cotacoes = ParseArquivo(arquivo);

            foreach (var cotacao in cotacoes)
            {
                if (cotacao.TipoMercado == 10 &&
                    tickersSet.Contains(cotacao.Ticker) &&
                    !resultado.ContainsKey(cotacao.Ticker))
                {
                    resultado[cotacao.Ticker] = cotacao.PrecoFechamento;
                    tickersSet.Remove(cotacao.Ticker);
                }
            }
        }

        return resultado;
    }

    /// <summary>
    /// Converte o valor inteiro do arquivo para decimal com 2 casas.
    /// Ex: "0000000003850" => 38.50m
    /// </summary>
    private static decimal ParsePreco(string valorBruto)
    {
        if (long.TryParse(valorBruto.Trim(), out var valor))
            return valor / 100m;
        return 0m;
    }
}
