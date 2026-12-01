using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using RachaConta.Api.Usuarios;
using RachaConta.IntegrationTests.Infraestrutura;

namespace RachaConta.IntegrationTests;

[Collection(ColecaoDaApi.Nome)]
public class AutenticacaoTests(ApiFactory api)
{
    [Fact]
    public async Task CadastroELogin_DevolvemUmTokenQueAbreAsRotasProtegidas()
    {
        var pessoa = await api.CriarPessoaAsync("Ana Souza");

        var eu = await ClienteDaApi.LerAsync<UsuarioResponse>(await pessoa.Cliente.GetAsync("/api/auth/eu"), HttpStatusCode.OK);

        Assert.Equal(new UsuarioResponse(pessoa.Id, "Ana Souza", pessoa.Email, EhVisitante: false), eu);
    }

    [Fact]
    public async Task Cadastro_ComOMesmoEmailEmMaiusculas_Retorna409()
    {
        var pessoa = await api.CriarPessoaAsync();

        var resposta = await api.CriarCliente().PostAsJsonAsync(
            "/api/auth/registrar", new { nome = "Outra", email = pessoa.Email.ToUpperInvariant(), senha = ClienteDaApi.Senha });

        var problema = await ClienteDaApi.LerProblemaAsync(resposta, HttpStatusCode.Conflict);
        Assert.Equal("Já existe uma conta com este e-mail.", problema.Detail);
    }

    [Fact]
    public async Task Cadastro_ComDadosInvalidos_Retorna400ComOErroDeCadaCampo()
    {
        var resposta = await api.CriarCliente().PostAsJsonAsync("/api/auth/registrar", new { nome = " ", email = "nao-e-email", senha = "curta" });

        var problema = await ClienteDaApi.LerProblemaAsync(resposta, HttpStatusCode.BadRequest);
        Assert.Equal(["email", "nome", "senha"], problema.Errors.Keys.Order());
    }

    [Fact]
    public async Task Login_ComSenhaErradaOuEmailSemConta_DaAMesmaResposta()
    {
        var pessoa = await api.CriarPessoaAsync();
        var cliente = api.CriarCliente();

        var senhaErrada = await cliente.PostAsJsonAsync("/api/auth/login", new { email = pessoa.Email, senha = "senha-errada-123" });
        var semConta = await cliente.PostAsJsonAsync("/api/auth/login", new { email = ClienteDaApi.EmailUnico(), senha = ClienteDaApi.Senha });

        Assert.Equal("E-mail ou senha incorretos.", (await ClienteDaApi.LerProblemaAsync(senhaErrada, HttpStatusCode.Unauthorized)).Detail);
        Assert.Equal("E-mail ou senha incorretos.", (await ClienteDaApi.LerProblemaAsync(semConta, HttpStatusCode.Unauthorized)).Detail);
    }

    [Fact]
    public async Task RotaProtegida_SemTokenOuComTokenInvalido_Retorna401()
    {
        var cliente = api.CriarCliente();
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/grupos")).StatusCode);

        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "isto-nao-e-um-token");
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/grupos")).StatusCode);
    }

    [Fact]
    public async Task Eu_ComTokenDeUmaContaQueNaoExisteMais_Retorna401()
    {
        var pessoa = await api.CriarPessoaAsync();
        await using (var db = api.CriarDbContext())
        {
            await db.Users.Where(u => u.Id == pessoa.Id).ExecuteDeleteAsync();
        }

        Assert.Equal(HttpStatusCode.Unauthorized, (await pessoa.Cliente.GetAsync("/api/auth/eu")).StatusCode);
    }
}
