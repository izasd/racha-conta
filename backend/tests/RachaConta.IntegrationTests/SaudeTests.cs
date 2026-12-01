using System.Net;
using Microsoft.AspNetCore.Hosting;
using Npgsql;
using RachaConta.IntegrationTests.Infraestrutura;

namespace RachaConta.IntegrationTests;

[Collection(ColecaoDaApi.Nome)]
public class SaudeTests(ApiFactory api)
{
    [Fact]
    public async Task Saude_ComOBancoNoAr_Retorna200()
    {
        var resposta = await api.CriarCliente().GetAsync("/api/saude");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
        Assert.Equal("Healthy", await resposta.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Saude_ComAConexaoEmFormatoDeUrl_Retorna200()
    {
        // O formato que serviços como o Neon mostram para copiar: postgresql://usuario:senha@host:porta/banco
        var conexao = new NpgsqlConnectionStringBuilder(api.ConnectionString);
        var url = $"postgresql://{Uri.EscapeDataString(conexao.Username!)}:{Uri.EscapeDataString(conexao.Password!)}"
            + $"@{conexao.Host}:{conexao.Port}/{conexao.Database}?sslmode=disable";

        await using var comUrl = api.WithWebHostBuilder(host => host.UseSetting("ConnectionStrings:RachaConta", url));
        var resposta = await comUrl.CreateClient().GetAsync("/api/saude");

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);
    }

    [Fact]
    public async Task Saude_SemConseguirFalarComOBanco_Retorna503()
    {
        // Porta 1: nada escuta ali, então a conexão é recusada na hora.
        await using var semBanco = api.WithWebHostBuilder(host =>
            host.UseSetting("ConnectionStrings:RachaConta", "Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x"));

        var resposta = await semBanco.CreateClient().GetAsync("/api/saude");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, resposta.StatusCode);
        Assert.Equal("Unhealthy", await resposta.Content.ReadAsStringAsync());
    }
}
