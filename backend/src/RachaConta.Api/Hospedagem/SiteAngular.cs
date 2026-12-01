using Microsoft.AspNetCore.StaticFiles;

namespace RachaConta.Api.Hospedagem;

/// <summary>
/// Serve o site Angular publicado junto com a API, a partir da pasta wwwroot (o Dockerfile copia
/// o build do frontend para lá). Assim o site e a API ficam no mesmo endereço, sem CORS, e o link
/// de convite (/convite/...) abre direto no site.
/// Em desenvolvimento a pasta não existe e o site continua rodando no ng serve.
/// </summary>
public static class SiteAngular
{
    private const string Index = "index.html";

    private static readonly StaticFileOptions Arquivos = new() { OnPrepareResponse = DefinirCache };

    public static IApplicationBuilder UseSiteAngular(this WebApplication app) =>
        EstaPublicado(app) ? app.UseStaticFiles(Arquivos) : app;

    public static IEndpointRouteBuilder MapSiteAngular(this WebApplication app)
    {
        if (!EstaPublicado(app))
        {
            return app;
        }

        // Uma rota inexistente da API continua sendo um 404 da API (ProblemDetails), e não a página.
        app.MapFallback("/api/{**rota}", () => TypedResults.NotFound()).ExcludeFromDescription();

        // A raiz e as rotas do Angular (/grupos, /convite/abc...) recebem o index.html, inclusive
        // ao recarregar a página, e o roteador do Angular mostra a página certa. Arquivos que não
        // existem (/x.js) dão 404.
        app.MapFallbackToFile("{**rota:nonfile}", Index, Arquivos);

        return app;
    }

    private static bool EstaPublicado(WebApplication app) =>
        app.Environment.WebRootFileProvider.GetFileInfo(Index).Exists;

    private static void DefinirCache(StaticFileResponseContext contexto)
    {
        var nome = contexto.File.Name;

        contexto.Context.Response.Headers.CacheControl = nome switch
        {
            // Muda a cada versão e aponta para os arquivos novos: o navegador sempre confere.
            Index => "no-cache",

            // O Angular põe o hash do conteúdo no nome (main-ABCD1234.js): uma versão nova tem outro nome.
            _ when nome.EndsWith(".js", StringComparison.Ordinal) || nome.EndsWith(".css", StringComparison.Ordinal)
                => "public, max-age=31536000, immutable",

            _ => "public, max-age=3600",
        };
    }
}
