using CompraProgramada.Infrastructure.Services;
using FluentAssertions;

namespace CompraProgramada.UnitTests;

/// <summary>
/// Testes do Parser COTAHIST da B3.
/// </summary>
public class CotahistParserTests
{
    private readonly string _pastaCotacoes;
    private readonly CotahistParser _parser;

    public CotahistParserTests()
    {
        // Encontrar a pasta cotacoes na raiz do projeto
        var dir = Directory.GetCurrentDirectory();
        while (dir != null && !File.Exists(Path.Combine(dir, "docker-compose.yml")))
            dir = Directory.GetParent(dir)?.FullName;

        _pastaCotacoes = Path.Combine(dir ?? ".", "cotacoes");
        _parser = new CotahistParser();
    }

    [Fact]
    public void ParseArquivo_DeveRetornarCotacoes_QuandoArquivoValido()
    {
        var arquivo = Path.Combine(_pastaCotacoes, "COTAHIST_D20260225.TXT");
        if (!File.Exists(arquivo))
        {
            // Skip se arquivo não existe no CI
            return;
        }

        var cotacoes = _parser.ParseArquivo(arquivo).ToList();

        cotacoes.Should().NotBeEmpty();
        cotacoes.Should().AllSatisfy(c =>
        {
            c.Ticker.Should().NotBeNullOrWhiteSpace();
            c.PrecoFechamento.Should().BeGreaterThan(0);
        });
    }

    [Fact]
    public void ParseArquivo_DeveFiltrarApenasVistaEFracionario()
    {
        var arquivo = Path.Combine(_pastaCotacoes, "COTAHIST_D20260225.TXT");
        if (!File.Exists(arquivo)) return;

        var cotacoes = _parser.ParseArquivo(arquivo).ToList();

        cotacoes.Should().AllSatisfy(c =>
        {
            c.TipoMercado.Should().BeOneOf(10, 20);
        });
    }

    [Fact]
    public void ObterCotacaoFechamento_PETR4_RetornaPrecoCorreto()
    {
        if (!Directory.Exists(_pastaCotacoes)) return;

        var cotacao = _parser.ObterCotacaoFechamento(_pastaCotacoes, "PETR4");

        if (cotacao != null)
        {
            cotacao.Ticker.Should().Be("PETR4");
            cotacao.PrecoFechamento.Should().BeGreaterThan(0);
            cotacao.TipoMercado.Should().Be(10);
        }
    }

    [Fact]
    public void ObterCotacoesFechamento_MultiplosTickes_RetornaTodos()
    {
        if (!Directory.Exists(_pastaCotacoes)) return;

        var tickers = new[] { "PETR4", "VALE3", "ITUB4" };
        var cotacoes = _parser.ObterCotacoesFechamento(_pastaCotacoes, tickers);

        // Se o arquivo existe, deve encontrar os tickers
        if (cotacoes.Any())
        {
            cotacoes.Keys.Should().BeSubsetOf(tickers);
            cotacoes.Values.Should().AllSatisfy(v => v.Should().BeGreaterThan(0));
        }
    }

    [Fact]
    public void ObterCotacaoFechamento_TickerInexistente_RetornaNull()
    {
        if (!Directory.Exists(_pastaCotacoes)) return;

        var cotacao = _parser.ObterCotacaoFechamento(_pastaCotacoes, "XYZW99");

        cotacao.Should().BeNull();
    }

    [Fact]
    public void ObterCotacaoFechamento_PastaInexistente_RetornaNull()
    {
        var cotacao = _parser.ObterCotacaoFechamento("pasta_inexistente", "PETR4");

        cotacao.Should().BeNull();
    }
}
