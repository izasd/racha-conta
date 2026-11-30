using RachaConta.Domain;

namespace RachaConta.Tests.Domain;

public class DivisaoPorPorcentagemTests
{
    // Ids em ordem conhecida: Id(1) < Id(2) < Id(3)...
    private static Guid Id(int n) => new($"00000000-0000-0000-0000-{n:D12}");

    private static IReadOnlyDictionary<Guid, long> Dividir(long total, params (int Pessoa, int PontosBase)[] porcentagens)
    {
        var pontosBase = porcentagens.ToDictionary(p => Id(p.Pessoa), p => p.PontosBase);

        Assert.True(Divisao.TentarDividirPorPorcentagem(total, pontosBase, out var partes, out var erro), erro);
        return partes;
    }

    private static long[] EmOrdemDeId(IReadOnlyDictionary<Guid, long> partes) =>
        partes.OrderBy(p => p.Key).Select(p => p.Value).ToArray();

    [Fact]
    public void DivisaoExata_CadaUmFicaComSuaPorcentagem()
    {
        var partes = Dividir(10_000, (1, 6_000), (2, 2_500), (3, 1_500));

        Assert.Equal([6_000, 2_500, 1_500], EmOrdemDeId(partes));
    }

    [Fact]
    public void CentavoQueSobra_VaiParaQuemPerdeuMaisNoArredondamento()
    {
        // 20% e 80% de R$ 1,01: 20,2 e 80,8 centavos. Arredondando para baixo, sobra 1 centavo,
        // que vai para quem perdeu 0,8 (e não para o primeiro Id, que perdeu só 0,2).
        var partes = Dividir(101, (1, 2_000), (2, 8_000));

        Assert.Equal([20, 81], EmOrdemDeId(partes));
    }

    [Fact]
    public void QuemTemParteExata_NaoRecebeCentavoAMais()
    {
        // 50% de R$ 0,40 é exato (20); 25,5% e 24,5% dão 10,2 e 9,8. Sobra 1 centavo, que vai
        // para quem perdeu 0,8, mesmo com o primeiro Id tendo a parte exata.
        var partes = Dividir(40, (1, 5_000), (2, 2_550), (3, 2_450));

        Assert.Equal([20, 10, 10], EmOrdemDeId(partes));
    }

    [Fact]
    public void NoEmpate_CentavoVaiParaOPrimeiroEmOrdemDeId()
    {
        // 50% de R$ 100,01 é R$ 50,005 para os dois: perdem o mesmo, e decide a ordem de Id.
        var partes = Dividir(10_001, (2, 5_000), (1, 5_000));

        Assert.Equal([5_001, 5_000], EmOrdemDeId(partes));
    }

    [Fact]
    public void TercosComDuasCasas_SomamOTotal()
    {
        // 33,33% + 33,33% + 33,34% de R$ 0,10: 3,333 + 3,333 + 3,334 centavos. O centavo que
        // sobra vai para a maior fração (0,334).
        var partes = Dividir(10, (1, 3_333), (2, 3_333), (3, 3_334));

        Assert.Equal([3, 3, 4], EmOrdemDeId(partes));
    }

    [Fact]
    public void UmParticipanteCom100PorCento_FicaComOTotal()
    {
        Assert.Equal([12_345], EmOrdemDeId(Dividir(12_345, (1, Divisao.CemPorCento))));
    }

    [Fact]
    public void ResultadoNaoDependeDaOrdemDosParticipantes()
    {
        Assert.Equal(
            Dividir(10_001, (1, 3_333), (2, 3_333), (3, 3_334)),
            Dividir(10_001, (3, 3_334), (1, 3_333), (2, 3_333)));
    }

    [Fact]
    public void ValoresVariados_SomamOTotalEFicamAMenosDeUmCentavoDoValorExato()
    {
        // Semente fixa, para o teste ser reproduzível.
        var aleatorio = new Random(20261130);

        for (var caso = 0; caso < 1_000; caso++)
        {
            var total = aleatorio.NextInt64(0, 1_000_000_001);
            var quantidade = aleatorio.Next(1, 8);

            // Sorteia pontos de corte entre 0 e 100% para gerar porcentagens que somam 100%.
            var cortes = Enumerable.Range(0, quantidade - 1).Select(_ => aleatorio.Next(1, Divisao.CemPorCento)).ToList();
            cortes.AddRange([0, Divisao.CemPorCento]);
            var limites = cortes.Distinct().Order().ToList();
            var porcentagens = limites.Zip(limites.Skip(1), (inicio, fim) => fim - inicio).ToList();

            var pontosBase = porcentagens.Select((p, i) => (Id(i + 1), p)).ToDictionary(x => x.Item1, x => x.p);
            Assert.True(Divisao.TentarDividirPorPorcentagem(total, pontosBase, out var partes, out var erro), erro);

            Assert.Equal(total, partes.Values.Sum());
            foreach (var (pessoa, parte) in partes)
            {
                var exato = total * (decimal)pontosBase[pessoa] / Divisao.CemPorCento;
                Assert.True(Math.Abs(parte - exato) < 1, $"Caso {caso}: parte {parte}, valor exato {exato}.");
            }
        }
    }

    [Fact]
    public void PorcentagensQueSomamMenosQue100_DizQuantoFalta()
    {
        var pontosBase = new Dictionary<Guid, int> { [Id(1)] = 5_000, [Id(2)] = 4_950 };

        Assert.False(Divisao.TentarDividirPorPorcentagem(10_000, pontosBase, out var partes, out var erro));

        Assert.Null(partes);
        Assert.Equal("As porcentagens somam 99,5%, 0,5% a menos que 100%.", erro);
    }

    [Fact]
    public void PorcentagensQueSomamMaisQue100_DizQuantoPassa()
    {
        var pontosBase = new Dictionary<Guid, int> { [Id(1)] = 6_000, [Id(2)] = 4_001 };

        Assert.False(Divisao.TentarDividirPorPorcentagem(10_000, pontosBase, out _, out var erro));

        Assert.Equal("As porcentagens somam 100,01%, 0,01% a mais que 100%.", erro);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(Divisao.CemPorCento + 1)]
    public void PorcentagemForaDoIntervalo_Recusa(int pontosBase)
    {
        var porcentagens = new Dictionary<Guid, int> { [Id(1)] = Divisao.CemPorCento - pontosBase, [Id(2)] = pontosBase };

        Assert.False(Divisao.TentarDividirPorPorcentagem(10_000, porcentagens, out _, out var erro));

        Assert.Equal("Cada porcentagem precisa ser maior que 0% e no máximo 100%.", erro);
    }

    [Fact]
    public void SemParticipantes_Recusa()
    {
        Assert.False(Divisao.TentarDividirPorPorcentagem(10_000, new Dictionary<Guid, int>(), out _, out var erro));

        Assert.Equal("Escolha pelo menos um participante.", erro);
    }
}
