using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using RachaConta.Api.Despesas;
using RachaConta.Api.Grupos;
using RachaConta.Api.Usuarios;

namespace RachaConta.IntegrationTests.Infraestrutura;

/// <summary>Uma pessoa com conta, já autenticada no <see cref="Cliente"/>.</summary>
public record Pessoa(HttpClient Cliente, Guid Id, string Nome, string Email);

/// <summary>Atalhos para os passos que quase todo teste repete: criar conta, criar grupo, ler respostas.</summary>
internal static class ClienteDaApi
{
    public const string Senha = "senha-dos-testes-123";

    /// <summary>As mesmas opções da API: nomes em camelCase e enums como texto.</summary>
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static readonly DateOnly Hoje = new(2026, 11, 30);

    private static int _ultimoIp;

    public static string EmailUnico() => $"{Guid.NewGuid():N}@teste.com";

    /// <summary>
    /// Cliente HTTP com um endereço IP só dele, para que os limites por IP de um teste
    /// não interfiram nos outros.
    /// </summary>
    public static HttpClient CriarCliente(this WebApplicationFactory<Program> api)
    {
        var n = Interlocked.Increment(ref _ultimoIp);
        var cliente = api.CreateClient();
        cliente.DefaultRequestHeaders.Add(IpDoClienteDeTeste.Cabecalho, $"10.{(n >> 16) & 255}.{(n >> 8) & 255}.{n & 255}");
        return cliente;
    }

    /// <summary>Cria uma conta com e-mail novo e devolve a pessoa com o cliente já autenticado.</summary>
    public static async Task<Pessoa> CriarPessoaAsync(this WebApplicationFactory<Program> api, string nome = "Pessoa de Teste")
    {
        var cliente = api.CriarCliente();
        var email = EmailUnico();

        var cadastro = await cliente.PostAsJsonAsync("/api/auth/registrar", new { nome, email, senha = Senha });
        await LerAsync<UsuarioResponse>(cadastro, HttpStatusCode.Created);

        var login = await LerAsync<LoginResponse>(
            await cliente.PostAsJsonAsync("/api/auth/login", new { email, senha = Senha }), HttpStatusCode.OK);

        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);
        return new Pessoa(cliente, login.Usuario.Id, nome, email);
    }

    public static async Task<GrupoResponse> CriarGrupoAsync(this Pessoa pessoa, string nome = "Viagem para Floripa")
    {
        var resposta = await pessoa.Cliente.PostAsJsonAsync("/api/grupos", new { nome });
        return await LerAsync<GrupoResponse>(resposta, HttpStatusCode.Created);
    }

    public static async Task<GrupoResponse> EntrarAsync(this Pessoa pessoa, GrupoResponse grupo)
    {
        var resposta = await pessoa.Cliente.PostAsync($"/api/grupos/entrar/{grupo.CodigoConvite}", content: null);
        return await LerAsync<GrupoResponse>(resposta, HttpStatusCode.OK);
    }

    /// <summary>Um grupo criado pela primeira pessoa, com todas as outras já dentro.</summary>
    public static async Task<GrupoResponse> CriarGrupoComAsync(this Pessoa dono, params Pessoa[] outras)
    {
        var grupo = await dono.CriarGrupoAsync();
        foreach (var pessoa in outras)
        {
            await pessoa.EntrarAsync(grupo);
        }
        return grupo;
    }

    /// <summary>Despesa dividida igualmente entre os participantes, com a data de <see cref="Hoje"/>.</summary>
    public static Task<DespesaResponse> LancarDespesaAsync(
        this Pessoa quemLanca, GrupoResponse grupo, Pessoa quemPagou, long valorCentavos, params Pessoa[] participantes) =>
        quemLanca.LancarDespesaAsync(grupo, new
        {
            descricao = "Despesa de teste",
            valorCentavos,
            pagoPorId = quemPagou.Id,
            data = Hoje,
            participantes = participantes.Select(p => new { usuarioId = p.Id }),
        });

    public static async Task<DespesaResponse> LancarDespesaAsync(this Pessoa quemLanca, GrupoResponse grupo, object corpo)
    {
        var resposta = await quemLanca.Cliente.PostAsJsonAsync($"/api/grupos/{grupo.Id}/despesas", corpo, Json);
        return await LerAsync<DespesaResponse>(resposta, HttpStatusCode.Created);
    }

    public static async Task<T> LerAsync<T>(HttpResponseMessage resposta, HttpStatusCode esperado)
    {
        await ConferirStatusAsync(resposta, esperado);
        return (await resposta.Content.ReadFromJsonAsync<T>(Json))!;
    }

    /// <summary>Confere o status e o formato ProblemDetails (application/problem+json) do erro.</summary>
    public static async Task<HttpValidationProblemDetails> LerProblemaAsync(HttpResponseMessage resposta, HttpStatusCode esperado)
    {
        await ConferirStatusAsync(resposta, esperado);
        Assert.Equal("application/problem+json", resposta.Content.Headers.ContentType?.MediaType);

        var problema = (await resposta.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(Json))!;
        Assert.Equal((int)esperado, problema.Status);
        return problema;
    }

    private static async Task ConferirStatusAsync(HttpResponseMessage resposta, HttpStatusCode esperado)
    {
        if (resposta.StatusCode != esperado)
        {
            Assert.Fail($"Esperava {(int)esperado}, mas a API respondeu {(int)resposta.StatusCode}: {await resposta.Content.ReadAsStringAsync()}");
        }
    }
}
