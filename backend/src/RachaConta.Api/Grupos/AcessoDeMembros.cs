using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using RachaConta.Api.Dados;
using RachaConta.Api.Usuarios;

namespace RachaConta.Api.Grupos;

/// <summary>
/// Rotas de um grupo específico (/api/grupos/{id}/...): exigem login e só respondem para os
/// membros dele. Quem não é membro recebe 404, a mesma resposta de um grupo que não existe,
/// para não revelar quais grupos existem.
/// </summary>
public static class AcessoDeMembros
{
    public static RouteGroupBuilder MapRotasDoGrupo(this IEndpointRouteBuilder app) =>
        app.MapGroup("/api/grupos/{id:guid}")
            .RequireAuthorization()
            .AddEndpointFilter(SomenteMembrosAsync);

    public static ProblemHttpResult GrupoNaoEncontrado() =>
        TypedResults.Problem(
            detail: "Grupo não encontrado.",
            statusCode: StatusCodes.Status404NotFound);

    private static async ValueTask<object?> SomenteMembrosAsync(
        EndpointFilterInvocationContext contexto, EndpointFilterDelegate proximo)
    {
        var http = contexto.HttpContext;

        // A restrição {id:guid} já recusa o que não é Guid; o TryParse só evita supor isso aqui.
        if (!Guid.TryParse(http.Request.RouteValues["id"]?.ToString(), out var grupoId))
        {
            return GrupoNaoEncontrado();
        }

        var usuarioId = http.User.ObterIdDoUsuario();
        var db = http.RequestServices.GetRequiredService<AppDbContext>();

        var ehMembro = await db.GroupMembers
            .AnyAsync(m => m.GroupId == grupoId && m.UserId == usuarioId, http.RequestAborted);

        return ehMembro ? await proximo(contexto) : GrupoNaoEncontrado();
    }
}
