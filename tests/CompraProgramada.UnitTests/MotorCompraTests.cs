using CompraProgramada.Application.Services;
using FluentAssertions;

namespace CompraProgramada.UnitTests;

/// <summary>
/// Testes do Motor de Compra — datas de execução (RN-020 a RN-022).
/// </summary>
public class MotorCompraTests
{
    [Fact]
    public void ObterProximaDataCompra_Dia5DiaUtil_RetornaDia5()
    {
        // 5 de fevereiro 2026 = quinta-feira (dia útil)
        var data = new DateTime(2026, 2, 5);
        var resultado = MotorCompraService.ObterProximaDataCompra(data);
        resultado.Should().Be(new DateTime(2026, 2, 5));
    }

    [Fact]
    public void ObterProximaDataCompra_Dia15Domingo_RetornaSegunda16()
    {
        // 15 de fevereiro 2026 = domingo → deve ir para 16 (segunda)
        var data = new DateTime(2026, 2, 15);
        var resultado = MotorCompraService.ObterProximaDataCompra(data);
        resultado.Should().Be(new DateTime(2026, 2, 16));
    }

    [Fact]
    public void ObterProximaDataCompra_Dia25DiaUtil_RetornaDia25()
    {
        // 25 de fevereiro 2026 = quarta-feira (dia útil)
        var data = new DateTime(2026, 2, 25);
        var resultado = MotorCompraService.ObterProximaDataCompra(data);
        resultado.Should().Be(new DateTime(2026, 2, 25));
    }

    [Fact]
    public void ObterProximaDataCompra_Dia7_RetornaDia15OuAjuste()
    {
        // 7 de fevereiro 2026 → próxima data de compra é dia 15
        var data = new DateTime(2026, 2, 7);
        var resultado = MotorCompraService.ObterProximaDataCompra(data);
        resultado.Day.Should().BeInRange(15, 17); // 15 pode cair em weekend
    }

    [Fact]
    public void ObterProximaDataCompra_Dia5Sabado_RetornaSegunda7()
    {
        // Encontrar um mês onde dia 5 cai em sábado
        // Setembro 2026: dia 5 = sábado
        var data = new DateTime(2026, 9, 5);
        var resultado = MotorCompraService.ObterProximaDataCompra(data);
        resultado.Should().Be(new DateTime(2026, 9, 7)); // Segunda-feira
        resultado.DayOfWeek.Should().Be(DayOfWeek.Monday);
    }

    [Fact]
    public void ObterProximaDataCompra_Dia1_RetornaDia5OuAjustado()
    {
        // Dia 1 → próxima data de compra é dia 5
        var data = new DateTime(2026, 3, 1);
        var resultado = MotorCompraService.ObterProximaDataCompra(data);
        resultado.Day.Should().Be(5); // 5 de março 2026 = quinta (dia útil)
    }

    [Fact]
    public void ObterProximaDataCompra_Dia26_RetornaDia5ProximoMes()
    {
        // Após dia 25, próxima compra é dia 5 do mês seguinte
        var data = new DateTime(2026, 2, 26);
        var resultado = MotorCompraService.ObterProximaDataCompra(data);
        resultado.Month.Should().Be(3);
        resultado.Day.Should().Be(5);
    }
}
