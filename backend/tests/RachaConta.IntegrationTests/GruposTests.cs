using System.Net;
using System.Net.Http.Json;
using RachaConta.Api.Grupos;
using RachaConta.IntegrationTests.Infraestrutura;

namespace RachaConta.IntegrationTests;

[Collection(ColecaoDaApi.Nome)]
public class GruposTests(ApiFactory api)
{
    [Fact]
    public async Task CriarGrupo_QuemCriaJaEntraComoMembro()
    {
        var ana = await api.CriarPessoaAsync("Ana");

        var resposta = await ana.Cliente.PostAsJsonAsync("/api/grupos", new { nome = "  Casa da praia  " });
        var grupo = await ClienteDaApi.LerAsync<GrupoResponse>(resposta, HttpStatusCode.Created);

        Assert.Equal($"/api/grupos/{grupo.Id}", resposta.Headers.Location?.OriginalString);
        Assert.Equal("Casa da praia", grupo.Nome);
        Assert.Equal(Group.TamanhoCodigoConvite, grupo.CodigoConvite.Length);
        Assert.Equal(ana.Id, grupo.CriadoPorId);
        Assert.Equal([(ana.Id, "Ana", 0L)], grupo.Membros.Select(m => (m.Id, m.Nome, m.SaldoCentavos)));
    }

    [Fact]
    public async Task CriarGrupo_SemNome_Retorna400()
    {
        var ana = await api.CriarPessoaAsync();

        var resposta = await ana.Cliente.PostAsJsonAsync("/api/grupos", new { nome = "   " });

        var problema = await ClienteDaApi.LerProblemaAsync(resposta, HttpStatusCode.BadRequest);
        Assert.Equal(["nome"], problema.Errors.Keys);
    }

    [Fact]
    public async Task Convite_ColocaAPessoaNoGrupo_ERepetirNaoDuplica()
    {
        var ana = await api.CriarPessoaAsync("Ana");
        var bruno = await api.CriarPessoaAsync("Bruno");
        var grupo = await ana.CriarGrupoAsync();

        await bruno.EntrarAsync(grupo);
        var deNovo = await bruno.EntrarAsync(grupo);

        Assert.Equal(["Ana", "Bruno"], deNovo.Membros.Select(m => m.Nome));
    }

    [Fact]
    public async Task Convite_Inexistente_Retorna404ComOQueFazer()
    {
        var bruno = await api.CriarPessoaAsync();

        var resposta = await bruno.Cliente.PostAsync("/api/grupos/entrar/naoexiste123", content: null);

        var problema = await ClienteDaApi.LerProblemaAsync(resposta, HttpStatusCode.NotFound);
        Assert.Equal("Convite inválido. Confira o link ou peça um novo a alguém do grupo.", problema.Detail);
    }

    [Fact]
    public async Task ListarGrupos_MostraSoOsGruposDaPessoa_DoUltimoEmQueEntrouParaOPrimeiro()
    {
        var ana = await api.CriarPessoaAsync();
        var bruno = await api.CriarPessoaAsync();
        var primeiro = await ana.CriarGrupoAsync("Primeiro");
        var segundo = await ana.CriarGrupoAsync("Segundo");
        await bruno.CriarGrupoAsync("Só do Bruno");

        var grupos = await ClienteDaApi.LerAsync<List<GrupoResumoResponse>>(await ana.Cliente.GetAsync("/api/grupos"), HttpStatusCode.OK);

        Assert.Equal([segundo.Id, primeiro.Id], grupos.Select(g => g.Id));
    }

    [Theory]
    [InlineData("GET", "")]
    [InlineData("GET", "/despesas")]
    [InlineData("POST", "/despesas")]
    [InlineData("GET", "/saldos")]
    [InlineData("GET", "/sugestoes")]
    [InlineData("POST", "/pagamentos")]
    [InlineData("GET", "/atividades")]
    public async Task QuemNaoEMembro_RecebeOMesmo404DeUmGrupoQueNaoExiste(string metodo, string rota)
    {
        var ana = await api.CriarPessoaAsync();
        var intrusa = await api.CriarPessoaAsync();
        var grupo = await ana.CriarGrupoAsync();

        async Task<string?> DetalheAsync(Guid grupoId)
        {
            var requisicao = new HttpRequestMessage(new HttpMethod(metodo), $"/api/grupos/{grupoId}{rota}");
            if (metodo == "POST")
            {
                requisicao.Content = JsonContent.Create(new { });
            }
            var resposta = await intrusa.Cliente.SendAsync(requisicao);
            return (await ClienteDaApi.LerProblemaAsync(resposta, HttpStatusCode.NotFound)).Detail;
        }

        Assert.Equal("Grupo não encontrado.", await DetalheAsync(grupo.Id));
        Assert.Equal("Grupo não encontrado.", await DetalheAsync(Guid.NewGuid()));
    }
}
