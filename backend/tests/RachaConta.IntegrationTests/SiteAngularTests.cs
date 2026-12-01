using System.Net;
using Microsoft.AspNetCore.Hosting;
using RachaConta.IntegrationTests.Infraestrutura;

namespace RachaConta.IntegrationTests;

[Collection(ColecaoDaApi.Nome)]
public sealed class SiteAngularTests(ApiFactory api) : IDisposable
{
    private readonly DirectoryInfo _wwwroot = CriarSitePublicado();

    [Fact]
    public async Task ComOSitePublicado_ServeOSiteNaRaiz_EAApiContinuaEmApi()
    {
        await using var site = api.WithWebHostBuilder(host => host.UseSetting(WebHostDefaults.WebRootKey, _wwwroot.FullName));
        var cliente = site.CriarCliente();

        // A raiz e as rotas do Angular (inclusive ao recarregar a página ou abrir um convite)
        // devolvem o index.html, que o navegador sempre revalida.
        foreach (var caminho in new[] { "/", "/grupos", "/grupos/0199a1b2-0000-7000-8000-000000000001", "/convite/T7HtbKtcwAKp" })
        {
            var pagina = await cliente.GetAsync(caminho);
            Assert.Equal(HttpStatusCode.OK, pagina.StatusCode);
            Assert.Equal("text/html", pagina.Content.Headers.ContentType?.MediaType);
            Assert.Contains("<app-root>", await pagina.Content.ReadAsStringAsync());
            Assert.True(pagina.Headers.CacheControl?.NoCache);
        }

        var script = await cliente.GetAsync("/main-ABCD1234.js");
        Assert.Equal(HttpStatusCode.OK, script.StatusCode);
        Assert.Equal(TimeSpan.FromDays(365), script.Headers.CacheControl?.MaxAge);
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync("/chunk-NAOEXISTE.js")).StatusCode);

        // A API responde como sempre, e uma rota dela que não existe é um 404 da API, não a página.
        Assert.Equal(HttpStatusCode.OK, (await cliente.GetAsync("/api/saude")).StatusCode);
        await ClienteDaApi.LerProblemaAsync(await cliente.GetAsync("/api/rota-que-nao-existe"), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task SemOSitePublicado_SoAApiResponde()
    {
        var cliente = api.CriarCliente();

        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync("/")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync("/grupos")).StatusCode);
    }

    public void Dispose() => _wwwroot.Delete(recursive: true);

    private static DirectoryInfo CriarSitePublicado()
    {
        var wwwroot = Directory.CreateTempSubdirectory("rachaconta-wwwroot-");
        File.WriteAllText(Path.Combine(wwwroot.FullName, "index.html"), """<!doctype html><base href="/"><app-root></app-root>""");
        File.WriteAllText(Path.Combine(wwwroot.FullName, "main-ABCD1234.js"), "console.log('ok');");
        return wwwroot;
    }
}
