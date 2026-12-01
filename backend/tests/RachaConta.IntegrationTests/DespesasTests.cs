using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using RachaConta.Api.Despesas;
using RachaConta.Domain;
using RachaConta.IntegrationTests.Infraestrutura;

namespace RachaConta.IntegrationTests;

[Collection(ColecaoDaApi.Nome)]
public class DespesasTests(ApiFactory api)
{
    [Fact]
    public async Task DivisaoIgual_OCentavoQueSobraVaiParaOPrimeiroIdEAsPartesFicamNoBanco()
    {
        var ana = await api.CriarPessoaAsync();
        var bruno = await api.CriarPessoaAsync();
        var grupo = await ana.CriarGrupoComAsync(bruno);

        var despesa = await ana.LancarDespesaAsync(grupo, ana, 10_001, ana, bruno);

        var primeiro = new[] { ana.Id, bruno.Id }.Order().First();
        Assert.Equal(TipoDivisao.Igual, despesa.TipoDivisao);
        Assert.Equal(5_001, despesa.Partes.Single(p => p.UsuarioId == primeiro).ValorCentavos);
        Assert.Equal(10_001, despesa.Partes.Sum(p => p.ValorCentavos));

        await using var db = api.CriarDbContext();
        Assert.Equal(10_001, await db.ExpenseShares.Where(p => p.ExpenseId == despesa.Id).SumAsync(p => p.ValorCentavos));
    }

    [Fact]
    public async Task PorValor_QueNaoFecha_Retorna400DizendoQuantoFalta()
    {
        var ana = await api.CriarPessoaAsync();
        var bruno = await api.CriarPessoaAsync();
        var grupo = await ana.CriarGrupoComAsync(bruno);

        var resposta = await ana.Cliente.PostAsJsonAsync($"/api/grupos/{grupo.Id}/despesas", new
        {
            descricao = "Mercado",
            valorCentavos = 10_000,
            pagoPorId = ana.Id,
            data = ClienteDaApi.Hoje,
            tipoDivisao = "porValor",
            participantes = new[] { new { usuarioId = ana.Id, valorCentavos = 6_000 }, new { usuarioId = bruno.Id, valorCentavos = 3_000 } },
        });

        var problema = await ClienteDaApi.LerProblemaAsync(resposta, HttpStatusCode.BadRequest);
        Assert.Equal(
            ["As partes somam R$ 90,00, R$ 10,00 a menos que o total da despesa (R$ 100,00)."],
            problema.Errors["participantes"]);
    }

    [Fact]
    public async Task PorPorcentagem_GuardaAPorcentagemDigitadaEOValorDeCadaUm()
    {
        var ana = await api.CriarPessoaAsync();
        var bruno = await api.CriarPessoaAsync();
        var grupo = await ana.CriarGrupoComAsync(bruno);

        var despesa = await ana.LancarDespesaAsync(grupo, new
        {
            descricao = "Internet",
            valorCentavos = 9_999,
            pagoPorId = bruno.Id,
            data = ClienteDaApi.Hoje,
            tipoDivisao = "porPorcentagem",
            participantes = new[] { new { usuarioId = ana.Id, porcentagem = 66.67m }, new { usuarioId = bruno.Id, porcentagem = 33.33m } },
        });

        // 66,67% de 99,99 = 66,663333 e 33,33% = 33,326667: o centavo que sobra vai para o Bruno,
        // que perdeu mais no arredondamento.
        Assert.Equal((6_666, 66.67m), Parte(despesa, ana.Id));
        Assert.Equal((3_333, 33.33m), Parte(despesa, bruno.Id));
    }

    [Fact]
    public async Task Participante_DeForaDoGrupo_Retorna400()
    {
        var ana = await api.CriarPessoaAsync();
        var deFora = await api.CriarPessoaAsync();
        var grupo = await ana.CriarGrupoAsync();

        var resposta = await ana.Cliente.PostAsJsonAsync($"/api/grupos/{grupo.Id}/despesas", new
        {
            descricao = "Jantar",
            valorCentavos = 1_000,
            pagoPorId = ana.Id,
            data = ClienteDaApi.Hoje,
            participantes = new[] { new { usuarioId = ana.Id }, new { usuarioId = deFora.Id } },
        });

        var problema = await ClienteDaApi.LerProblemaAsync(resposta, HttpStatusCode.BadRequest);
        Assert.Equal(["participantes"], problema.Errors.Keys);
    }

    [Fact]
    public async Task Editar_SubstituiTudo_ETiraDoBancoAsPartesDeQuemSaiu()
    {
        var ana = await api.CriarPessoaAsync();
        var bruno = await api.CriarPessoaAsync();
        var caio = await api.CriarPessoaAsync();
        var grupo = await ana.CriarGrupoComAsync(bruno, caio);
        var despesa = await ana.LancarDespesaAsync(grupo, ana, 9_000, ana, bruno, caio);

        var resposta = await bruno.Cliente.PutAsJsonAsync($"/api/grupos/{grupo.Id}/despesas/{despesa.Id}", new
        {
            descricao = "Jantar (só o Bruno)",
            valorCentavos = 4_000,
            pagoPorId = bruno.Id,
            data = ClienteDaApi.Hoje,
            participantes = new[] { new { usuarioId = bruno.Id } },
        });
        var editada = await ClienteDaApi.LerAsync<DespesaResponse>(resposta, HttpStatusCode.OK);

        Assert.Equal([(bruno.Id, 4_000L)], editada.Partes.Select(p => (p.UsuarioId, p.ValorCentavos)));
        await using var db = api.CriarDbContext();
        Assert.Equal([bruno.Id], await db.ExpenseShares.Where(p => p.ExpenseId == despesa.Id).Select(p => p.UserId).ToListAsync());
    }

    [Fact]
    public async Task EdicoesAoMesmoTempo_NuncaDeixamAsPartesSomandoOutroValor()
    {
        var ana = await api.CriarPessoaAsync();
        var bruno = await api.CriarPessoaAsync();
        var caio = await api.CriarPessoaAsync();
        var grupo = await ana.CriarGrupoComAsync(bruno, caio);
        var despesa = await ana.LancarDespesaAsync(grupo, ana, 3_000, ana, bruno, caio);

        // Cada edição usa outro total e outros participantes; sem o bloqueio da linha da despesa,
        // partes de edições diferentes se misturavam.
        Pessoa[][] combinacoes = [[ana], [ana, bruno], [bruno, caio], [ana, bruno, caio], [caio]];
        var edicoes = Enumerable.Range(0, 20).Select(i =>
        {
            var participantes = combinacoes[i % combinacoes.Length];
            return ana.Cliente.PutAsJsonAsync($"/api/grupos/{grupo.Id}/despesas/{despesa.Id}", new
            {
                descricao = $"Edição {i}",
                valorCentavos = 1_000 + i * 37,
                pagoPorId = ana.Id,
                data = ClienteDaApi.Hoje,
                participantes = participantes.Select(p => new { usuarioId = p.Id }),
            });
        });

        var respostas = await Task.WhenAll(edicoes);

        Assert.All(respostas, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));
        await using var db = api.CriarDbContext();
        var gravada = await db.Expenses.Include(d => d.Partes).SingleAsync(d => d.Id == despesa.Id);
        Assert.Equal(gravada.ValorCentavos, gravada.Partes.Sum(p => p.ValorCentavos));
    }

    [Fact]
    public async Task Excluir_ApagaAsPartesJunto_EDepoisRetorna404()
    {
        var ana = await api.CriarPessoaAsync();
        var grupo = await ana.CriarGrupoAsync();
        var despesa = await ana.LancarDespesaAsync(grupo, ana, 1_000, ana);
        var url = $"/api/grupos/{grupo.Id}/despesas/{despesa.Id}";

        Assert.Equal(HttpStatusCode.NoContent, (await ana.Cliente.DeleteAsync(url)).StatusCode);

        await using var db = api.CriarDbContext();
        Assert.False(await db.ExpenseShares.AnyAsync(p => p.ExpenseId == despesa.Id));
        var problema = await ClienteDaApi.LerProblemaAsync(await ana.Cliente.DeleteAsync(url), HttpStatusCode.NotFound);
        Assert.Equal("Despesa não encontrada.", problema.Detail);
    }

    [Fact]
    public async Task Despesa_DeOutroGrupo_NaoApareceNemPeloId()
    {
        var ana = await api.CriarPessoaAsync();
        var viagem = await ana.CriarGrupoAsync("Viagem");
        var casa = await ana.CriarGrupoAsync("Casa");
        var despesaDaViagem = await ana.LancarDespesaAsync(viagem, ana, 1_000, ana);

        var resposta = await ana.Cliente.GetAsync($"/api/grupos/{casa.Id}/despesas/{despesaDaViagem.Id}");

        await ClienteDaApi.LerProblemaAsync(resposta, HttpStatusCode.NotFound);
    }

    private static (long Valor, decimal? Porcentagem) Parte(DespesaResponse despesa, Guid usuarioId)
    {
        var parte = despesa.Partes.Single(p => p.UsuarioId == usuarioId);
        return (parte.ValorCentavos, parte.Porcentagem);
    }
}
