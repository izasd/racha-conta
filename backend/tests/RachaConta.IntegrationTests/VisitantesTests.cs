using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using RachaConta.Api.Atividades;
using RachaConta.Api.Grupos;
using RachaConta.Api.Saldos;
using RachaConta.Api.Usuarios;
using RachaConta.IntegrationTests.Infraestrutura;

namespace RachaConta.IntegrationTests;

[Collection(ColecaoDaApi.Nome)]
public class VisitantesTests(ApiFactory api)
{
    private async Task<(Pessoa Visitante, GrupoResponse Grupo)> EntrarComoVisitanteAsync()
    {
        var cliente = api.CriarCliente();
        var login = await ClienteDaApi.LerAsync<LoginResponse>(
            await cliente.PostAsync("/api/auth/visitante", content: null), HttpStatusCode.OK);
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);

        var resumo = (await ClienteDaApi.LerAsync<List<GrupoResumoResponse>>(await cliente.GetAsync("/api/grupos"), HttpStatusCode.OK)).Single();
        var grupo = await ClienteDaApi.LerAsync<GrupoResponse>(await cliente.GetAsync($"/api/grupos/{resumo.Id}"), HttpStatusCode.OK);

        return (new Pessoa(cliente, login.Usuario.Id, login.Usuario.Nome, login.Usuario.Email), grupo);
    }

    [Fact]
    public async Task Visitante_GanhaOGrupoDeExemplo_ComSaldosQueFecham()
    {
        var (visitante, grupo) = await EntrarComoVisitanteAsync();

        Assert.Equal("Viagem para Floripa", grupo.Nome);
        Assert.Equal(["Visitante", "Bruno", "Carla", "Diego"], grupo.Membros.Select(m => m.Nome));
        Assert.Equal(0, grupo.Membros.Sum(m => m.SaldoCentavos));
        Assert.True(grupo.Membros[0].SaldoCentavos < 0, "o visitante deveria ter algo a pagar");

        var atividades = await ClienteDaApi.LerAsync<List<AtividadeResponse>>(
            await visitante.Cliente.GetAsync($"/api/grupos/{grupo.Id}/atividades"), HttpStatusCode.OK);
        Assert.Equal(5, atividades.Count(a => a.Tipo == TipoDeAtividade.Despesa));
        Assert.Equal(1, atividades.Count(a => a.Tipo == TipoDeAtividade.Pagamento));

        var sugestoes = await ClienteDaApi.LerAsync<List<SugestaoResponse>>(
            await visitante.Cliente.GetAsync($"/api/grupos/{grupo.Id}/sugestoes"), HttpStatusCode.OK);
        Assert.Contains(sugestoes, s => s.DeId == visitante.Id && s.ParaNome == "Bruno");
    }

    [Fact]
    public async Task Visitante_NaoEntraNoGrupoDeOutraPessoa()
    {
        var (visitante, _) = await EntrarComoVisitanteAsync();
        var ana = await api.CriarPessoaAsync();
        var grupoDaAna = await ana.CriarGrupoAsync();

        var resposta = await visitante.Cliente.PostAsync($"/api/grupos/entrar/{grupoDaAna.CodigoConvite}", content: null);

        var problema = await ClienteDaApi.LerProblemaAsync(resposta, HttpStatusCode.Forbidden);
        Assert.Equal("Contas de visitante não entram em outros grupos. Crie uma conta para usar este convite.", problema.Detail);
    }

    [Fact]
    public async Task NinguemEntraNoGrupoDeUmVisitante_MasOProprioVisitantePodeAbrirOConvite()
    {
        var (visitante, grupo) = await EntrarComoVisitanteAsync();
        var ana = await api.CriarPessoaAsync();

        var resposta = await ana.Cliente.PostAsync($"/api/grupos/entrar/{grupo.CodigoConvite}", content: null);
        var problema = await ClienteDaApi.LerProblemaAsync(resposta, HttpStatusCode.Forbidden);
        Assert.Equal("Este grupo é de uma conta de visitante, que é temporária, e não aceita novos membros.", problema.Detail);

        await visitante.EntrarAsync(grupo);
    }

    [Fact]
    public async Task Limpeza_ApagaSoOsVisitantesExpirados_ComOsGruposDeles()
    {
        var (expirado, grupoExpirado) = await EntrarComoVisitanteAsync();
        var outroGrupoDoExpirado = await expirado.CriarGrupoAsync("Outro grupo do visitante");
        var (recente, grupoRecente) = await EntrarComoVisitanteAsync();
        var ana = await api.CriarPessoaAsync();
        var grupoDaAna = await ana.CriarGrupoAsync();

        // Envelhece em 25 horas a conta do visitante e as dos amigos de exemplo dele, que foram
        // criadas no mesmo instante.
        await using var db = api.CriarDbContext();
        var criadoEm = await db.Users.Where(u => u.Id == expirado.Id).Select(u => u.CriadoEm).SingleAsync();
        await db.Users
            .Where(u => u.EhVisitante && u.CriadoEm == criadoEm)
            .ExecuteUpdateAsync(u => u.SetProperty(x => x.CriadoEm, criadoEm.AddHours(-25)));

        var apagadas = await LimpezaDeVisitantes.ApagarExpiradasAsync(db, DateTime.UtcNow, CancellationToken.None);

        Assert.Equal(4, apagadas);
        Assert.False(await db.Users.AnyAsync(u => u.Id == expirado.Id));
        Assert.False(await db.Groups.AnyAsync(g => g.Id == grupoExpirado.Id || g.Id == outroGrupoDoExpirado.Id));
        Assert.True(await db.Users.AnyAsync(u => u.Id == recente.Id));
        Assert.True(await db.Users.AnyAsync(u => u.Id == ana.Id));
        Assert.Equal(2, await db.Groups.CountAsync(g => g.Id == grupoRecente.Id || g.Id == grupoDaAna.Id));
    }
}
