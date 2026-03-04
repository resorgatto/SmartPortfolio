using CompraProgramada.Domain.Entities;
using FluentAssertions;

namespace CompraProgramada.UnitTests;

/// <summary>
/// Testes do cálculo de Preço Médio (RN-041 a RN-044).
/// </summary>
public class CustodiaItemTests
{
    [Fact]
    public void AdicionarQuantidade_PrimeiraCompra_PrecoMedioIgualPrecoCompra()
    {
        // Arrange
        var custodia = new CustodiaItem { Ticker = "PETR4", Quantidade = 0, PrecoMedio = 0 };

        // Act
        custodia.AdicionarQuantidade(100, 35.00m);

        // Assert
        custodia.Quantidade.Should().Be(100);
        custodia.PrecoMedio.Should().Be(35.00m);
    }

    [Fact]
    public void AdicionarQuantidade_SegundaCompra_RecalculaPrecoMedio()
    {
        // Arrange - Compra 1: 100 ações a R$ 35,00
        var custodia = new CustodiaItem { Ticker = "PETR4", Quantidade = 100, PrecoMedio = 35.00m };

        // Act - Compra 2: 50 ações a R$ 38,00
        custodia.AdicionarQuantidade(50, 38.00m);

        // Assert - PM = (100×35 + 50×38) / 150 = R$ 36,00
        custodia.Quantidade.Should().Be(150);
        custodia.PrecoMedio.Should().Be(36.00m);
    }

    [Fact]
    public void AdicionarQuantidade_TerceiraCompra_ExemploDocumentacao()
    {
        // Arrange - Conforme exemplo do documento: 13 ações PM R$36,11
        var custodia = new CustodiaItem { Ticker = "PETR4", Quantidade = 13, PrecoMedio = 36.11m };

        // Act - Compra 3: 7 ações a R$ 38,00
        custodia.AdicionarQuantidade(7, 38.00m);

        // Assert - PM = (13×36,11 + 7×38) / 20 = R$ 36,77
        custodia.Quantidade.Should().Be(20);
        custodia.PrecoMedio.Should().Be(36.77m);
    }

    [Fact]
    public void RemoverQuantidade_VendaNaoAlteraPrecoMedio_RN043()
    {
        // Arrange - 18 ações PM R$ 36,11
        var custodia = new CustodiaItem { Ticker = "PETR4", Quantidade = 18, PrecoMedio = 36.11m };

        // Act - Vende 5 ações a R$ 40,00
        var lucro = custodia.RemoverQuantidade(5, 40.00m);

        // Assert - PM permanece R$ 36,11 (RN-043)
        custodia.Quantidade.Should().Be(13);
        custodia.PrecoMedio.Should().Be(36.11m);
        lucro.Should().Be(19.45m); // 5 × (40,00 - 36,11) = 19,45
    }

    [Fact]
    public void RemoverQuantidade_VendaComPrejuizo_RetornaValorNegativo()
    {
        // Arrange
        var custodia = new CustodiaItem { Ticker = "PETR4", Quantidade = 100, PrecoMedio = 35.00m };

        // Act
        var lucro = custodia.RemoverQuantidade(100, 30.00m);

        // Assert
        lucro.Should().Be(-500.00m); // 100 × (30 - 35) = -500
        custodia.Quantidade.Should().Be(0);
    }

    [Fact]
    public void RemoverQuantidade_QuantidadeInsuficiente_ThrowsException()
    {
        // Arrange
        var custodia = new CustodiaItem { Ticker = "PETR4", Quantidade = 10, PrecoMedio = 35.00m };

        // Act & Assert
        var action = () => custodia.RemoverQuantidade(20, 40.00m);
        action.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void CalcularPL_ComLucro_RetornaValorPositivo()
    {
        // RN-064: P/L = (Cotação Atual - PM) × Quantidade
        var custodia = new CustodiaItem { Ticker = "PETR4", Quantidade = 100, PrecoMedio = 35.00m };

        var pl = custodia.CalcularPL(40.00m);

        pl.Should().Be(500.00m); // (40 - 35) × 100
    }

    [Fact]
    public void CalcularPL_ComPrejuizo_RetornaValorNegativo()
    {
        var custodia = new CustodiaItem { Ticker = "PETR4", Quantidade = 100, PrecoMedio = 35.00m };

        var pl = custodia.CalcularPL(30.00m);

        pl.Should().Be(-500.00m);
    }

    [Fact]
    public void CalcularValorAtual_ReturnsCorrectValue()
    {
        var custodia = new CustodiaItem { Ticker = "PETR4", Quantidade = 24, PrecoMedio = 35.50m };

        var valor = custodia.CalcularValorAtual(37.00m);

        valor.Should().Be(888.00m); // 24 × 37
    }
}
