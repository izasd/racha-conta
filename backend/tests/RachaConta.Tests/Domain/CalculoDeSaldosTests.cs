using RachaConta.Domain;

namespace RachaConta.Tests.Domain;

public class CalculoDeSaldosTests
{
    private static readonly Guid Ana = Id(1);
    private static readonly Guid Bruno = Id(2);
    private static readonly Guid Caio = Id(3);
    private static readonly Guid Dora = Id(4);

    private static Guid Id(int n) => new($"00000000-0000-0000-0000-{n:D12}");

    private static DespesaDividida Igual(Guid pagoPor, long valor, params Guid[] participantes) =>
        new(pagoPor, valor, Divisao.DividirIgual(valor, participantes));

    [Fact]
    public void GrupoSemDespesas_TodosOsSaldosEmZero()
    {
        var saldos = CalculoDeSaldos.Calcular([Ana, Bruno, Caio], [], []);

        Assert.Equal([Ana, Bruno, Caio], saldos.Keys.Order());
        Assert.All(saldos.Values, saldo => Assert.Equal(0, saldo));
    }

    [Fact]
    public void CemReaisEntreTres_AsPartesSomamExatamenteDezMil()
    {
        var jantar = Igual(Ana, 10_000, Ana, Bruno, Caio);

        Assert.Equal(10_000, jantar.Partes.Values.Sum());

        var saldos = CalculoDeSaldos.Calcular([Ana, Bruno, Caio], [jantar], []);

        // A Ana pagou 10000 e a parte dela é 3334 (o centavo que sobra fica com ela).
        Assert.Equal(6_666, saldos[Ana]);
        Assert.Equal(-3_333, saldos[Bruno]);
        Assert.Equal(-3_333, saldos[Caio]);
    }

    [Fact]
    public void QuemPagouSemParticipar_TemOTotalAReceber()
    {
        var saldos = CalculoDeSaldos.Calcular([Ana, Bruno, Caio, Dora], [Igual(Dora, 9_000, Ana, Bruno, Caio)], []);

        Assert.Equal(9_000, saldos[Dora]);
        Assert.All([saldos[Ana], saldos[Bruno], saldos[Caio]], saldo => Assert.Equal(-3_000, saldo));
    }

    [Fact]
    public void MembroQueNaoParticipaDeNada_FicaComZero()
    {
        var saldos = CalculoDeSaldos.Calcular([Ana, Bruno, Dora], [Igual(Ana, 5_000, Ana, Bruno)], []);

        Assert.Equal(0, saldos[Dora]);
    }

    [Fact]
    public void VariasDespesas_OsSaldosSeAcumulam()
    {
        // O Bruno pagou 30 só para a Ana, e o Caio pagou 30 só para o Bruno:
        // a Ana deve 30, o Bruno fica quite e o Caio tem 30 a receber.
        var despesas = new[] { Igual(Bruno, 3_000, Ana), Igual(Caio, 3_000, Bruno) };

        var saldos = CalculoDeSaldos.Calcular([Ana, Bruno, Caio], despesas, []);

        Assert.Equal(-3_000, saldos[Ana]);
        Assert.Equal(0, saldos[Bruno]);
        Assert.Equal(3_000, saldos[Caio]);
    }

    [Fact]
    public void PagamentoDoValorDaDivida_ZeraOsDois()
    {
        // A Ana pagou 60 para os dois: o Bruno deve 30 a ela.
        var almoco = Igual(Ana, 6_000, Ana, Bruno);

        var saldos = CalculoDeSaldos.Calcular([Ana, Bruno], [almoco], [new Pagamento(Bruno, Ana, 3_000)]);

        Assert.Equal(0, saldos[Ana]);
        Assert.Equal(0, saldos[Bruno]);
    }

    [Fact]
    public void PagamentoParcial_ReduzADividaNoValorPago()
    {
        var almoco = Igual(Ana, 6_000, Ana, Bruno);

        var saldos = CalculoDeSaldos.Calcular([Ana, Bruno], [almoco], [new Pagamento(Bruno, Ana, 1_000)]);

        Assert.Equal(2_000, saldos[Ana]);
        Assert.Equal(-2_000, saldos[Bruno]);
    }

    [Fact]
    public void PagamentoAlemDaDivida_InverteQuemDeve()
    {
        var almoco = Igual(Ana, 6_000, Ana, Bruno);

        var saldos = CalculoDeSaldos.Calcular([Ana, Bruno], [almoco], [new Pagamento(Bruno, Ana, 5_000)]);

        Assert.Equal(-2_000, saldos[Ana]);
        Assert.Equal(2_000, saldos[Bruno]);
    }

    [Fact]
    public void PessoaQueNaoEstaEntreOsMembros_TambemEntraNoResultado()
    {
        // Quem não está na lista de membros, mas aparece numa despesa, não pode sumir da conta.
        var saldos = CalculoDeSaldos.Calcular([Ana], [Igual(Ana, 1_000, Ana, Bruno)], []);

        Assert.Equal(-500, saldos[Bruno]);
        Assert.Equal(0, saldos.Values.Sum());
    }

    [Fact]
    public void SomaDosSaldosDoGrupo_EhSempreZero()
    {
        // 500 grupos sorteados (semente fixa, para o teste ser reproduzível), com despesas de
        // valores e participantes variados e pagamentos entre os membros.
        var aleatorio = new Random(20261127);

        for (var grupo = 0; grupo < 500; grupo++)
        {
            var membros = Enumerable.Range(0, aleatorio.Next(1, 11)).Select(_ => GuidAleatorio(aleatorio)).ToList();

            var despesas = Enumerable.Range(0, aleatorio.Next(0, 30))
                .Select(_ =>
                {
                    var participantes = membros.Where(_ => aleatorio.Next(2) == 0).ToArray();
                    return Igual(
                        membros[aleatorio.Next(membros.Count)],
                        aleatorio.NextInt64(1, 1_000_000_001),
                        participantes.Length > 0 ? participantes : [membros[0]]);
                })
                .ToList();

            var pagamentos = Enumerable.Range(0, membros.Count < 2 ? 0 : aleatorio.Next(0, 10))
                .Select(_ =>
                {
                    var de = aleatorio.Next(membros.Count);
                    var para = (de + aleatorio.Next(1, membros.Count)) % membros.Count;
                    return new Pagamento(membros[de], membros[para], aleatorio.NextInt64(1, 100_000_001));
                })
                .ToList();

            var saldos = CalculoDeSaldos.Calcular(membros, despesas, pagamentos);

            Assert.True(saldos.Values.Sum() == 0, $"No grupo {grupo}, os saldos somam {saldos.Values.Sum()}.");
        }
    }

    [Fact]
    public void DespesaComPartesQueNaoSomamOTotal_LancaExcecao()
    {
        var quebrada = new DespesaDividida(Ana, 10_000, new Dictionary<Guid, long> { [Ana] = 3_333, [Bruno] = 3_333 });

        var erro = Assert.Throws<ArgumentException>(() => CalculoDeSaldos.Calcular([Ana, Bruno], [quebrada], []));
        Assert.Contains("somam 6666 centavos", erro.Message);
    }

    [Fact]
    public void DespesaComParteNegativa_LancaExcecao()
    {
        // Soma 1000, mas com uma parte negativa compensando a outra.
        var quebrada = new DespesaDividida(Ana, 1_000, new Dictionary<Guid, long> { [Ana] = 1_500, [Bruno] = -500 });

        Assert.Throws<ArgumentException>(() => CalculoDeSaldos.Calcular([Ana, Bruno], [quebrada], []));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    public void PagamentoSemValorPositivo_LancaExcecao(long valor)
    {
        Assert.Throws<ArgumentException>(() => CalculoDeSaldos.Calcular([Ana, Bruno], [], [new Pagamento(Ana, Bruno, valor)]));
    }

    [Fact]
    public void PagamentoParaSiMesmo_LancaExcecao()
    {
        Assert.Throws<ArgumentException>(() => CalculoDeSaldos.Calcular([Ana], [], [new Pagamento(Ana, Ana, 100)]));
    }

    private static Guid GuidAleatorio(Random aleatorio)
    {
        var bytes = new byte[16];
        aleatorio.NextBytes(bytes);
        return new Guid(bytes);
    }
}
