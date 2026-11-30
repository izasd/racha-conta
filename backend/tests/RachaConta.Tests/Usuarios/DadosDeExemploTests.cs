using RachaConta.Api.Usuarios;
using RachaConta.Domain;

namespace RachaConta.Tests.Usuarios;

public class DadosDeExemploTests
{
    private static readonly Guid Visitante = Guid.CreateVersion7();
    private static readonly Guid Bruno = Guid.CreateVersion7();
    private static readonly Guid Carla = Guid.CreateVersion7();
    private static readonly Guid Diego = Guid.CreateVersion7();

    private static readonly DateTime Agora = new(2026, 11, 30, 15, 0, 0, DateTimeKind.Utc);

    private static readonly GrupoDeExemplo Exemplo = DadosDeExemplo.MontarGrupo(Visitante, Bruno, Carla, Diego, Agora);

    [Fact]
    public void Grupo_EhDoVisitanteComOsQuatroMembros()
    {
        Assert.Equal("Viagem para Floripa", Exemplo.Grupo.Nome);
        Assert.Equal(Visitante, Exemplo.Grupo.CriadoPorId);
        Assert.Equal([Visitante, Bruno, Carla, Diego], Exemplo.Grupo.Membros.OrderBy(m => m.EntrouEm).Select(m => m.UserId));
    }

    [Fact]
    public void Despesas_UsamAsTresFormasDeDivisao()
    {
        Assert.Equal(
            [TipoDivisao.Igual, TipoDivisao.PorPorcentagem, TipoDivisao.PorValor],
            Exemplo.Despesas.Select(d => d.TipoDivisao).Distinct());
    }

    [Fact]
    public void Despesas_SaoDoGrupo_ComAsPartesSomandoOTotal()
    {
        Assert.All(Exemplo.Despesas, d =>
        {
            Assert.Equal(Exemplo.Grupo.Id, d.GroupId);
            Assert.Equal(d.ValorCentavos, d.Partes.Sum(p => p.ValorCentavos));
        });
        Assert.All(Exemplo.Pagamentos, p => Assert.Equal(Exemplo.Grupo.Id, p.GroupId));
    }

    [Fact]
    public void PontosBase_SoNaDivisaoPorPorcentagem()
    {
        Assert.All(Exemplo.Despesas, d => Assert.All(d.Partes, p =>
            Assert.Equal(d.TipoDivisao == TipoDivisao.PorPorcentagem, p.PontosBase is not null)));
    }

    [Fact]
    public void Datas_FicamNasDuasUltimasSemanas()
    {
        var hoje = DateOnly.FromDateTime(Agora);

        Assert.All(Exemplo.Despesas.Select(d => d.Data).Concat(Exemplo.Pagamentos.Select(p => p.Data)), data =>
            Assert.InRange(data, hoje.AddDays(-14), hoje));
    }

    [Fact]
    public void Saldos_MostramOsDoisLados_EOVisitanteDeveAoBruno()
    {
        var saldos = CalculoDeSaldos.Calcular(
            [Visitante, Bruno, Carla, Diego],
            Exemplo.Despesas.Select(d => new DespesaDividida(
                d.PagoPorId, d.ValorCentavos, d.Partes.ToDictionary(p => p.UserId, p => p.ValorCentavos))),
            Exemplo.Pagamentos.Select(p => new Pagamento(p.DeUserId, p.ParaUserId, p.ValorCentavos)));

        Assert.Equal(0, saldos.Values.Sum());
        Assert.True(saldos[Visitante] < 0, "o visitante deveria ter algo a pagar");
        Assert.True(saldos[Bruno] > 0, "o Bruno deveria ter algo a receber");
        Assert.Contains(Simplificacao.Simplificar(saldos), p => p.DeId == Visitante && p.ParaId == Bruno);
    }
}
