using System.Net;
using System.Net.Http.Json;
using RachaConta.Api.Atividades;
using RachaConta.Api.Grupos;
using RachaConta.Api.Pagamentos;
using RachaConta.Api.Saldos;
using RachaConta.IntegrationTests.Infraestrutura;

namespace RachaConta.IntegrationTests;

[Collection(ColecaoDaApi.Nome)]
public class SaldosEPagamentosTests(ApiFactory api)
{
    /// <summary>
    /// Ana paga R$ 90 do jantar dos três; Bruno paga R$ 30 do táxi dele e do Caio.
    /// Ana: +90 − 30 = +60. Bruno: +30 − 30 − 15 = −15. Caio: −30 − 15 = −45.
    /// </summary>
    private async Task<(GrupoResponse Grupo, Pessoa Ana, Pessoa Bruno, Pessoa Caio)> MontarGrupoAsync()
    {
        var ana = await api.CriarPessoaAsync("Ana");
        var bruno = await api.CriarPessoaAsync("Bruno");
        var caio = await api.CriarPessoaAsync("Caio");
        var grupo = await ana.CriarGrupoComAsync(bruno, caio);

        await ana.LancarDespesaAsync(grupo, ana, 9_000, ana, bruno, caio);
        await bruno.LancarDespesaAsync(grupo, bruno, 3_000, bruno, caio);

        return (grupo, ana, bruno, caio);
    }

    [Fact]
    public async Task Saldos_SomamZero_EASugestaoZeraTodoMundo()
    {
        var (grupo, ana, bruno, caio) = await MontarGrupoAsync();

        var saldos = await Saldos(ana, grupo);
        var sugestoes = await ClienteDaApi.LerAsync<List<SugestaoResponse>>(
            await ana.Cliente.GetAsync($"/api/grupos/{grupo.Id}/sugestoes"), HttpStatusCode.OK);

        Assert.Equal([("Ana", 6_000L), ("Bruno", -1_500L), ("Caio", -4_500L)], saldos.Select(s => (s.Nome, s.SaldoCentavos)));
        Assert.Equal(
            [("Caio", "Ana", 4_500L), ("Bruno", "Ana", 1_500L)],
            sugestoes.Select(s => (s.DeNome, s.ParaNome, s.ValorCentavos)));
    }

    [Fact]
    public async Task ListaDeGrupos_TrazOMesmoSaldoQueOsSaldosDoGrupo()
    {
        var (grupo, ana, bruno, caio) = await MontarGrupoAsync();
        await caio.Cliente.PostAsJsonAsync($"/api/grupos/{grupo.Id}/pagamentos",
            new { deId = caio.Id, paraId = ana.Id, valorCentavos = 1_000, data = ClienteDaApi.Hoje });

        var saldos = (await Saldos(ana, grupo)).ToDictionary(s => s.UsuarioId, s => s.SaldoCentavos);

        foreach (var pessoa in new[] { ana, bruno, caio })
        {
            var lista = await ClienteDaApi.LerAsync<List<GrupoResumoResponse>>(await pessoa.Cliente.GetAsync("/api/grupos"), HttpStatusCode.OK);
            Assert.Equal(saldos[pessoa.Id], lista.Single(g => g.Id == grupo.Id).SaldoCentavos);
        }
    }

    [Fact]
    public async Task Pagamento_DiminuiADivida_ESeguindoAsSugestoesTodosFicamQuites()
    {
        var (grupo, ana, bruno, caio) = await MontarGrupoAsync();

        var resposta = await caio.Cliente.PostAsJsonAsync($"/api/grupos/{grupo.Id}/pagamentos",
            new { deId = caio.Id, paraId = ana.Id, valorCentavos = 4_500, data = ClienteDaApi.Hoje });
        await ClienteDaApi.LerAsync<PagamentoResponse>(resposta, HttpStatusCode.Created);
        Assert.Equal([("Ana", 1_500L), ("Bruno", -1_500L), ("Caio", 0L)], (await Saldos(ana, grupo)).Select(s => (s.Nome, s.SaldoCentavos)));

        await bruno.Cliente.PostAsJsonAsync($"/api/grupos/{grupo.Id}/pagamentos",
            new { deId = bruno.Id, paraId = ana.Id, valorCentavos = 1_500, data = ClienteDaApi.Hoje });

        Assert.All(await Saldos(ana, grupo), s => Assert.Equal(0, s.SaldoCentavos));
        Assert.Empty(await ClienteDaApi.LerAsync<List<SugestaoResponse>>(
            await ana.Cliente.GetAsync($"/api/grupos/{grupo.Id}/sugestoes"), HttpStatusCode.OK));
    }

    [Fact]
    public async Task Pagamento_ParaSiMesmoOuParaQuemNaoEDoGrupo_Retorna400()
    {
        var ana = await api.CriarPessoaAsync();
        var deFora = await api.CriarPessoaAsync();
        var grupo = await ana.CriarGrupoAsync();
        var url = $"/api/grupos/{grupo.Id}/pagamentos";

        var paraSi = await ana.Cliente.PostAsJsonAsync(url, new { deId = ana.Id, paraId = ana.Id, valorCentavos = 100, data = ClienteDaApi.Hoje });
        var paraFora = await ana.Cliente.PostAsJsonAsync(url, new { deId = ana.Id, paraId = deFora.Id, valorCentavos = 100, data = ClienteDaApi.Hoje });

        Assert.Equal(["paraId"], (await ClienteDaApi.LerProblemaAsync(paraSi, HttpStatusCode.BadRequest)).Errors.Keys);
        Assert.Equal(["paraId"], (await ClienteDaApi.LerProblemaAsync(paraFora, HttpStatusCode.BadRequest)).Errors.Keys);
    }

    [Fact]
    public async Task Atividades_JuntamDespesasEPagamentos_DaDataMaisRecenteParaAMaisAntiga()
    {
        var ana = await api.CriarPessoaAsync("Ana");
        var bruno = await api.CriarPessoaAsync("Bruno");
        var grupo = await ana.CriarGrupoComAsync(bruno);

        await ana.LancarDespesaAsync(grupo, new
        {
            descricao = "Antiga",
            valorCentavos = 1_000,
            pagoPorId = ana.Id,
            data = ClienteDaApi.Hoje.AddDays(-3),
            participantes = new[] { new { usuarioId = ana.Id }, new { usuarioId = bruno.Id } },
        });
        await ana.LancarDespesaAsync(grupo, ana, 2_000, ana, bruno);
        await bruno.Cliente.PostAsJsonAsync($"/api/grupos/{grupo.Id}/pagamentos",
            new { deId = bruno.Id, paraId = ana.Id, valorCentavos = 500, data = ClienteDaApi.Hoje });

        var atividades = await ClienteDaApi.LerAsync<List<AtividadeResponse>>(
            await bruno.Cliente.GetAsync($"/api/grupos/{grupo.Id}/atividades"), HttpStatusCode.OK);

        // No mesmo dia, vale a ordem em que foram registrados: o pagamento veio depois.
        Assert.Equal(
            [
                (TipoDeAtividade.Pagamento, (string?)null, "Bruno", (string?)"Ana"),
                (TipoDeAtividade.Despesa, "Despesa de teste", "Ana", null),
                (TipoDeAtividade.Despesa, "Antiga", "Ana", null),
            ],
            atividades.Select(a => (a.Tipo, a.Descricao, a.DeNome, a.ParaNome)));
    }

    private static async Task<List<SaldoResponse>> Saldos(Pessoa quemConsulta, GrupoResponse grupo) =>
        await ClienteDaApi.LerAsync<List<SaldoResponse>>(
            await quemConsulta.Cliente.GetAsync($"/api/grupos/{grupo.Id}/saldos"), HttpStatusCode.OK);
}
