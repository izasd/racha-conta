using RachaConta.Domain;

namespace RachaConta.Tests.Domain;

public class SimplificacaoTests
{
    // Ids em ordem conhecida: A < B < C < D < E.
    private static readonly Guid A = Id(1);
    private static readonly Guid B = Id(2);
    private static readonly Guid C = Id(3);
    private static readonly Guid D = Id(4);
    private static readonly Guid E = Id(5);

    private static Guid Id(int n) => new($"00000000-0000-0000-0000-{n:D12}");

    private static Dictionary<Guid, long> Saldos(params (Guid Pessoa, long Saldo)[] saldos) =>
        saldos.ToDictionary(s => s.Pessoa, s => s.Saldo);

    [Fact]
    public void ADeveABeBDeveAC_APagaDiretoParaC()
    {
        // O B pagou 30 só para o A, e o C pagou 30 só para o B.
        var despesas = new[]
        {
            new DespesaDividida(B, 3_000, Divisao.DividirIgual(3_000, [A])),
            new DespesaDividida(C, 3_000, Divisao.DividirIgual(3_000, [B])),
        };
        var saldos = CalculoDeSaldos.Calcular([A, B, C], despesas, []);

        Assert.Equal([new Pagamento(A, C, 3_000)], Simplificacao.Simplificar(saldos));
    }

    [Fact]
    public void TodosQuites_NenhumPagamento()
    {
        Assert.Empty(Simplificacao.Simplificar(Saldos((A, 0), (B, 0), (C, 0))));
    }

    [Fact]
    public void UmDevedor_PagaCadaCredor()
    {
        var pagamentos = Simplificacao.Simplificar(Saldos((A, -6_000), (B, 2_000), (C, 4_000)));

        Assert.Equal([new Pagamento(A, C, 4_000), new Pagamento(A, B, 2_000)], pagamentos);
    }

    [Fact]
    public void UmCredor_RecebeDeCadaDevedor()
    {
        var pagamentos = Simplificacao.Simplificar(Saldos((A, -1_000), (B, -2_000), (C, 3_000)));

        Assert.Equal([new Pagamento(B, C, 2_000), new Pagamento(A, C, 1_000)], pagamentos);
    }

    [Fact]
    public void MaiorDevedorPagaAoMaiorCredor_EEmpatesVaoPelaOrdemDeId()
    {
        // B deve mais e paga ao D, que tem mais a receber. Depois C e D ficam com 5 a receber
        // cada um: o empate vai para o C, que vem antes na ordem de Id.
        var pagamentos = Simplificacao.Simplificar(Saldos((A, -1_000), (B, -2_000), (C, 500), (D, 2_500)));

        Assert.Equal(
            [new Pagamento(B, D, 2_000), new Pagamento(A, C, 500), new Pagamento(A, D, 500)],
            pagamentos);
    }

    [Fact]
    public void ResultadoNaoDependeDaOrdemDosSaldos()
    {
        var umaOrdem = Saldos((A, -1_000), (B, -1_000), (C, 1_000), (D, 1_000));
        var outraOrdem = Saldos((D, 1_000), (B, -1_000), (C, 1_000), (A, -1_000));

        Assert.Equal(Simplificacao.Simplificar(umaOrdem), Simplificacao.Simplificar(outraOrdem));
    }

    [Fact]
    public void GruposVariados_OsPagamentosZeramTodosComNoMaximoNMenosUm()
    {
        // Semente fixa, para o teste ser reproduzível.
        var aleatorio = new Random(20261130);

        for (var grupo = 0; grupo < 1_000; grupo++)
        {
            var pessoas = Enumerable.Range(1, aleatorio.Next(1, 12)).Select(Id).ToList();

            // Saldos sorteados para todos menos o último, que fecha a conta em zero.
            var saldos = pessoas.SkipLast(1).ToDictionary(p => p, _ => aleatorio.NextInt64(-500_000, 500_001));
            saldos[pessoas[^1]] = -saldos.Values.Sum();

            var pagamentos = Simplificacao.Simplificar(saldos);

            var comSaldo = saldos.Count(s => s.Value != 0);
            Assert.True(pagamentos.Count <= Math.Max(comSaldo - 1, 0), $"Grupo {grupo}: {pagamentos.Count} pagamentos para {comSaldo} pessoas.");
            Assert.All(pagamentos, p =>
            {
                Assert.True(p.ValorCentavos > 0);
                Assert.True(saldos[p.DeId] < 0, "Só quem deve paga.");
                Assert.True(saldos[p.ParaId] > 0, "Só quem tem a receber recebe.");
            });

            // Somando o efeito dos pagamentos aos saldos, todo mundo fica quite.
            var efeito = CalculoDeSaldos.Calcular(pessoas, [], pagamentos);
            Assert.All(pessoas, p => Assert.Equal(0, saldos[p] + efeito[p]));
        }
    }

    [Fact]
    public void Limite_NemSempreAchaOMinimoDePagamentos()
    {
        // O mínimo aqui são 3 pagamentos: A paga 4 ao E, e B e C pagam 3 cada ao D. O guloso
        // começa pelo maior devedor (A) e pelo maior credor (D) e acaba precisando de 4. Achar
        // sempre o mínimo é NP-difícil; o guloso garante no máximo n − 1 (aqui, 4).
        var pagamentos = Simplificacao.Simplificar(Saldos((A, -400), (B, -300), (C, -300), (D, 600), (E, 400)));

        Assert.Equal(
            [new Pagamento(A, D, 400), new Pagamento(B, E, 300), new Pagamento(C, D, 200), new Pagamento(C, E, 100)],
            pagamentos);
    }

    [Fact]
    public void SaldosQueNaoSomamZero_LancaExcecao()
    {
        Assert.Throws<ArgumentException>(() => Simplificacao.Simplificar(Saldos((A, -100), (B, 99))));
    }
}
