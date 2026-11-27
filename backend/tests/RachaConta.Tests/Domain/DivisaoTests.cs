using RachaConta.Domain;

namespace RachaConta.Tests.Domain;

public class DivisaoTests
{
    // Ids em ordem conhecida: Id(1) < Id(2) < Id(3)...
    private static Guid Id(int n) => new($"00000000-0000-0000-0000-{n:D12}");

    [Fact]
    public void DividirIgual_CemReaisEntreTres_OCentavoQueSobraVaiParaOPrimeiro()
    {
        var partes = Divisao.DividirIgual(10_000, [Id(1), Id(2), Id(3)]);

        Assert.Equal(3334, partes[Id(1)]);
        Assert.Equal(3333, partes[Id(2)]);
        Assert.Equal(3333, partes[Id(3)]);
        Assert.Equal(10_000, partes.Values.Sum());
    }

    [Fact]
    public void DividirIgual_DivisaoExata_TodosFicamComOMesmoValor()
    {
        var partes = Divisao.DividirIgual(9_000, [Id(1), Id(2), Id(3)]);

        Assert.All(partes.Values, valor => Assert.Equal(3_000, valor));
    }

    [Fact]
    public void DividirIgual_VariosCentavosSobrando_UmParaCadaUmDosPrimeirosEmOrdemDeId()
    {
        // 10 centavos entre 4: base de 2, e sobram 2 centavos para os dois primeiros.
        var partes = Divisao.DividirIgual(10, [Id(4), Id(2), Id(3), Id(1)]);

        Assert.Equal([3, 3, 2, 2], partes.OrderBy(p => p.Key).Select(p => p.Value));
    }

    [Fact]
    public void DividirIgual_ResultadoNaoDependeDaOrdemDosParticipantes()
    {
        var esperado = Divisao.DividirIgual(10_001, [Id(1), Id(2), Id(3)]);

        Guid[][] outrasOrdens = [[Id(3), Id(2), Id(1)], [Id(2), Id(3), Id(1)], [Id(3), Id(1), Id(2)]];

        Assert.All(outrasOrdens, ordem => Assert.Equal(esperado, Divisao.DividirIgual(10_001, ordem)));
    }

    [Fact]
    public void DividirIgual_UmParticipante_FicaComOTotal()
    {
        var partes = Divisao.DividirIgual(4_550, [Id(1)]);

        Assert.Equal(4_550, Assert.Single(partes).Value);
    }

    [Fact]
    public void DividirIgual_TotalMenorQueONumeroDeParticipantes_AlguemFicaComZero()
    {
        var partes = Divisao.DividirIgual(2, [Id(1), Id(2), Id(3)]);

        Assert.Equal([1, 1, 0], partes.OrderBy(p => p.Key).Select(p => p.Value));
    }

    [Fact]
    public void DividirIgual_TotalZero_TodosFicamComZero()
    {
        var partes = Divisao.DividirIgual(0, [Id(1), Id(2)]);

        Assert.All(partes.Values, valor => Assert.Equal(0, valor));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 7)]
    [InlineData(99, 2)]
    [InlineData(10_000, 3)]
    [InlineData(12_345, 6)]
    [InlineData(1_000_000_000, 7)]
    [InlineData(999_999_999, 13)]
    public void DividirIgual_SomaIgualAoTotalEPartesDiferemNoMaximoUmCentavo(long total, int quantidade)
    {
        var partes = Divisao.DividirIgual(total, Enumerable.Range(1, quantidade).Select(Id).ToList());

        Assert.Equal(quantidade, partes.Count);
        Assert.Equal(total, partes.Values.Sum());
        Assert.InRange(partes.Values.Max() - partes.Values.Min(), 0, 1);
    }

    [Fact]
    public void DividirIgual_SemParticipantes_LancaExcecao()
    {
        Assert.Throws<ArgumentException>(() => Divisao.DividirIgual(100, []));
    }

    [Fact]
    public void DividirIgual_ParticipanteRepetido_LancaExcecao()
    {
        Assert.Throws<ArgumentException>(() => Divisao.DividirIgual(100, [Id(1), Id(2), Id(1)]));
    }

    [Fact]
    public void DividirIgual_TotalNegativo_LancaExcecao()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Divisao.DividirIgual(-1, [Id(1)]));
    }
}
