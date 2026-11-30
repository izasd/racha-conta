using RachaConta.Domain;

namespace RachaConta.Tests.Domain;

public class FormatacaoTests
{
    [Theory]
    [InlineData(0, "R$ 0,00")]
    [InlineData(5, "R$ 0,05")]
    [InlineData(1_250, "R$ 12,50")]
    [InlineData(123_456, "R$ 1.234,56")]
    [InlineData(1_000_000_000, "R$ 10.000.000,00")]
    [InlineData(-5, "-R$ 0,05")]
    [InlineData(-123_456, "-R$ 1.234,56")]
    public void Reais_FormataNoPadraoBrasileiro(long centavos, string esperado)
    {
        Assert.Equal(esperado, Formatacao.Reais(centavos));
    }

    [Fact]
    public void Reais_MenorLongPossivel_NaoEstoura()
    {
        Assert.Equal("-R$ 92.233.720.368.547.758,08", Formatacao.Reais(long.MinValue));
    }

    [Theory]
    [InlineData(10_000, "100%")]
    [InlineData(5_000, "50%")]
    [InlineData(5_050, "50,5%")]
    [InlineData(3_333, "33,33%")]
    [InlineData(1, "0,01%")]
    [InlineData(10_001, "100,01%")]
    public void Porcentagem_FormataPontosBase(long pontosBase, string esperado)
    {
        Assert.Equal(esperado, Formatacao.Porcentagem(pontosBase));
    }
}
