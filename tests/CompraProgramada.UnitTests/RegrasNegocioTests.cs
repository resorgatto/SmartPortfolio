using CompraProgramada.Domain.Entities;
using FluentAssertions;

namespace CompraProgramada.UnitTests;

/// <summary>
/// Testes da Cesta de Recomendação e IR Dedo-Duro.
/// </summary>
public class RegrasNegocioTests
{
    // ===== Cesta de Recomendação (RN-014 a RN-016) =====

    [Fact]
    public void Cesta_Validar_Com5Ativos100Percent_DeveFuncionar()
    {
        var cesta = new CestaRecomendacao
        {
            Itens = new List<ItemCesta>
            {
                new() { Ticker = "PETR4", Percentual = 30 },
                new() { Ticker = "VALE3", Percentual = 25 },
                new() { Ticker = "ITUB4", Percentual = 20 },
                new() { Ticker = "BBDC4", Percentual = 15 },
                new() { Ticker = "WEGE3", Percentual = 10 }
            }
        };

        var action = () => cesta.Validar();
        action.Should().NotThrow();
    }

    [Fact]
    public void Cesta_Validar_ComMenosDe5Ativos_DeveThrowRN014()
    {
        var cesta = new CestaRecomendacao
        {
            Itens = new List<ItemCesta>
            {
                new() { Ticker = "PETR4", Percentual = 50 },
                new() { Ticker = "VALE3", Percentual = 50 }
            }
        };

        var action = () => cesta.Validar();
        action.Should().Throw<ArgumentException>()
            .WithMessage("*5 ativos*");
    }

    [Fact]
    public void Cesta_Validar_SomaDiferenteDe100_DeveThrowRN015()
    {
        var cesta = new CestaRecomendacao
        {
            Itens = new List<ItemCesta>
            {
                new() { Ticker = "PETR4", Percentual = 30 },
                new() { Ticker = "VALE3", Percentual = 25 },
                new() { Ticker = "ITUB4", Percentual = 20 },
                new() { Ticker = "BBDC4", Percentual = 15 },
                new() { Ticker = "WEGE3", Percentual = 5 }
            }
        };

        var action = () => cesta.Validar();
        action.Should().Throw<ArgumentException>()
            .WithMessage("*100%*");
    }

    [Fact]
    public void Cesta_Validar_PercentualZero_DeveThrowRN016()
    {
        var cesta = new CestaRecomendacao
        {
            Itens = new List<ItemCesta>
            {
                new() { Ticker = "PETR4", Percentual = 40 },
                new() { Ticker = "VALE3", Percentual = 25 },
                new() { Ticker = "ITUB4", Percentual = 20 },
                new() { Ticker = "BBDC4", Percentual = 15 },
                new() { Ticker = "WEGE3", Percentual = 0 }
            }
        };

        var action = () => cesta.Validar();
        action.Should().Throw<ArgumentException>()
            .WithMessage("*maior que 0%*");
    }

    // ===== IR Dedo-Duro (RN-053) =====

    [Fact]
    public void IRDedoDuro_CalculoCorreto_ExemploDocumentacao()
    {
        // 8 ações PETR4 × R$ 35,00 = R$ 280,00 → IR = R$ 0,01
        var ir = ItemDistribuicao.CalcularIRDedoDuro(280.00m);
        ir.Should().Be(0.01m);
    }

    [Fact]
    public void IRDedoDuro_ValorMaior_CalculoCorreto()
    {
        // R$ 10.000 × 0,005% = R$ 0,50
        var ir = ItemDistribuicao.CalcularIRDedoDuro(10000.00m);
        ir.Should().Be(0.50m);
    }

    [Fact]
    public void IRDedoDuro_ValorPequeno_ArredondaPara2Casas()
    {
        // R$ 248,00 × 0,005% = R$ 0,0124 → R$ 0,01
        var ir = ItemDistribuicao.CalcularIRDedoDuro(248.00m);
        ir.Should().Be(0.01m);
    }

    // ===== Lote Padrão vs Fracionário (RN-031 a RN-033) =====

    [Fact]
    public void SepararLoteFracionario_350Acoes_3Lotes50Frac()
    {
        var (lotes, frac) = ItemOrdemCompra.SepararLoteFracionario(350);

        lotes.Should().Be(3);   // 300 ações via PETR4
        frac.Should().Be(50);   // 50 ações via PETR4F
    }

    [Fact]
    public void SepararLoteFracionario_28Acoes_0Lotes28Frac()
    {
        var (lotes, frac) = ItemOrdemCompra.SepararLoteFracionario(28);

        lotes.Should().Be(0);
        frac.Should().Be(28);
    }

    [Fact]
    public void SepararLoteFracionario_100Acoes_1Lote0Frac()
    {
        var (lotes, frac) = ItemOrdemCompra.SepararLoteFracionario(100);

        lotes.Should().Be(1);
        frac.Should().Be(0);
    }

    [Fact]
    public void SepararLoteFracionario_0Acoes_0Lotes0Frac()
    {
        var (lotes, frac) = ItemOrdemCompra.SepararLoteFracionario(0);

        lotes.Should().Be(0);
        frac.Should().Be(0);
    }

    // ===== Cliente (RN-001 a RN-013) =====

    [Fact]
    public void Cliente_CalcularValorParcela_DivideEm3()
    {
        var cliente = new Cliente { ValorMensal = 3000m };
        cliente.CalcularValorParcela().Should().Be(1000m);
    }

    [Fact]
    public void Cliente_CalcularValorParcela_ValorNaoExato()
    {
        var cliente = new Cliente { ValorMensal = 1000m };
        // 1000 / 3 = 333,33
        cliente.CalcularValorParcela().Should().Be(333.33m);
    }

    [Fact]
    public void Cliente_AlterarValorMensal_AbaixoMinimo_DeveThrow()
    {
        var cliente = new Cliente { ValorMensal = 1000m };

        var action = () => cliente.AlterarValorMensal(50m);
        action.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Cliente_AlterarValorMensal_AcimaMinimo_DeveAtualizar()
    {
        var cliente = new Cliente { ValorMensal = 1000m };

        cliente.AlterarValorMensal(6000m);

        cliente.ValorMensal.Should().Be(6000m);
    }

    [Fact]
    public void Cliente_Desativar_MudaStatusEPreencheDataSaida()
    {
        var cliente = new Cliente { Ativo = true };

        cliente.Desativar();

        cliente.Ativo.Should().BeFalse();
        cliente.DataSaida.Should().NotBeNull();
    }
}
