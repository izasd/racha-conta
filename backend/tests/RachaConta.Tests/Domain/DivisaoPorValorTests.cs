using RachaConta.Domain;

namespace RachaConta.Tests.Domain;

public class DivisaoPorValorTests
{
    private static readonly Guid Ana = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Bruno = new("00000000-0000-0000-0000-000000000002");
    private static readonly Guid Caio = new("00000000-0000-0000-0000-000000000003");

    [Fact]
    public void SomaIgualAoTotal_UsaOValorDeCadaUm()
    {
        var valores = new Dictionary<Guid, long> { [Ana] = 6_000, [Bruno] = 2_500, [Caio] = 1_500 };

        Assert.True(Divisao.TentarDividirPorValor(10_000, valores, out var partes, out var erro), erro);

        Assert.Equal(valores, partes);
    }

    [Fact]
    public void UmParticipante_FicaComOTotal()
    {
        Assert.True(Divisao.TentarDividirPorValor(4_550, new Dictionary<Guid, long> { [Ana] = 4_550 }, out var partes, out _));

        Assert.Equal(4_550, partes[Ana]);
    }

    [Fact]
    public void SomaMenorQueOTotal_DizQuantoFalta()
    {
        var valores = new Dictionary<Guid, long> { [Ana] = 6_000, [Bruno] = 3_000 };

        Assert.False(Divisao.TentarDividirPorValor(10_000, valores, out var partes, out var erro));

        Assert.Null(partes);
        Assert.Equal("As partes somam R$ 90,00, R$ 10,00 a menos que o total da despesa (R$ 100,00).", erro);
    }

    [Fact]
    public void SomaMaiorQueOTotal_DizQuantoPassa()
    {
        var valores = new Dictionary<Guid, long> { [Ana] = 6_000, [Bruno] = 4_001 };

        Assert.False(Divisao.TentarDividirPorValor(10_000, valores, out _, out var erro));

        Assert.Equal("As partes somam R$ 100,01, R$ 0,01 a mais que o total da despesa (R$ 100,00).", erro);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-500)]
    public void ParteSemValorPositivo_Recusa(long valor)
    {
        var valores = new Dictionary<Guid, long> { [Ana] = 10_000 - valor, [Bruno] = valor };

        Assert.False(Divisao.TentarDividirPorValor(10_000, valores, out _, out var erro));

        Assert.Equal("Cada parte precisa ser de pelo menos R$ 0,01.", erro);
    }

    [Fact]
    public void ParteMaiorQueOTotal_RecusaSemEstourarASoma()
    {
        var valores = new Dictionary<Guid, long> { [Ana] = long.MaxValue, [Bruno] = long.MaxValue };

        Assert.False(Divisao.TentarDividirPorValor(10_000, valores, out _, out var erro));

        Assert.Equal("Nenhuma parte pode ser maior que o total da despesa (R$ 100,00).", erro);
    }

    [Fact]
    public void SemParticipantes_Recusa()
    {
        Assert.False(Divisao.TentarDividirPorValor(10_000, new Dictionary<Guid, long>(), out _, out var erro));

        Assert.Equal("Escolha pelo menos um participante.", erro);
    }

    [Fact]
    public void TotalNegativo_LancaExcecao()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => Divisao.TentarDividirPorValor(-1, new Dictionary<Guid, long> { [Ana] = 1 }, out _, out _));
    }
}
