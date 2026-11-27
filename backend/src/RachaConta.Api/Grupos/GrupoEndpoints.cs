using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using RachaConta.Api.Dados;
using RachaConta.Api.Usuarios;

namespace RachaConta.Api.Grupos;

public static class GrupoEndpoints
{
    public static IEndpointRouteBuilder MapGrupoEndpoints(this IEndpointRouteBuilder app)
    {
        var grupos = app.MapGroup("/api/grupos").WithTags("Grupos").RequireAuthorization();

        grupos.MapPost("/", CriarGrupo)
            .WithSummary("Cria um grupo; quem cria já entra como membro");

        grupos.MapGet("/", ListarGrupos)
            .WithSummary("Lista os grupos do usuário, do que ele entrou por último para o primeiro");

        // Daqui para baixo, só membros do grupo (ver AcessoDeMembros).
        var grupo = app.MapRotasDoGrupo().WithTags("Grupos");

        grupo.MapGet("/", ObterGrupo)
            .WithSummary("Detalhes e membros do grupo")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<Results<Created<GrupoResponse>, ValidationProblem>> CriarGrupo(
        CriarGrupoRequest requisicao, ClaimsPrincipal principal, AppDbContext db, TimeProvider relogio, CancellationToken ct)
    {
        var nome = RegrasDeGrupo.NormalizarNome(requisicao.Nome);
        if (nome is null)
        {
            return TypedResults.ValidationProblem(new Dictionary<string, string[]>
            {
                ["nome"] = [$"Informe um nome com até {Group.TamanhoMaximoNome} caracteres."],
            });
        }

        var usuarioId = principal.ObterIdDoUsuario();
        var agora = relogio.GetUtcNow().UtcDateTime;

        var grupo = new Group
        {
            Nome = nome,
            CriadoPorId = usuarioId,
            CodigoConvite = GeradorDeConvite.Gerar(),
            CriadoEm = agora,
        };
        grupo.Membros.Add(new GroupMember { UserId = usuarioId, EntrouEm = agora });

        db.Groups.Add(grupo);
        await db.SaveChangesAsync(ct);

        var detalhes = await BuscarDetalhesAsync(db, grupo.Id, ct);
        return TypedResults.Created($"/api/grupos/{grupo.Id}", detalhes);
    }

    private static async Task<Ok<List<GrupoResumoResponse>>> ListarGrupos(
        ClaimsPrincipal principal, AppDbContext db, CancellationToken ct)
    {
        var usuarioId = principal.ObterIdDoUsuario();

        var grupos = await db.GroupMembers
            .Where(m => m.UserId == usuarioId)
            .OrderByDescending(m => m.EntrouEm)
            .ThenBy(m => m.GroupId)
            .Select(m => new GrupoResumoResponse(m.Grupo.Id, m.Grupo.Nome, m.Grupo.Membros.Count))
            .ToListAsync(ct);

        return TypedResults.Ok(grupos);
    }

    private static async Task<Results<Ok<GrupoResponse>, ProblemHttpResult>> ObterGrupo(
        Guid id, AppDbContext db, CancellationToken ct)
    {
        var grupo = await BuscarDetalhesAsync(db, id, ct);

        return grupo is null ? AcessoDeMembros.GrupoNaoEncontrado() : TypedResults.Ok(grupo);
    }

    /// <summary>Grupo com os membros na ordem em que entraram.</summary>
    private static Task<GrupoResponse?> BuscarDetalhesAsync(AppDbContext db, Guid id, CancellationToken ct) =>
        db.Groups
            .Where(g => g.Id == id)
            .Select(g => new GrupoResponse(
                g.Id,
                g.Nome,
                g.CodigoConvite,
                g.CriadoPorId,
                g.CriadoEm,
                g.Membros
                    .OrderBy(m => m.EntrouEm)
                    .ThenBy(m => m.UserId)
                    .Select(m => new MembroResponse(m.UserId, m.Usuario.Nome, m.EntrouEm))
                    .ToList()))
            .FirstOrDefaultAsync(ct);
}
