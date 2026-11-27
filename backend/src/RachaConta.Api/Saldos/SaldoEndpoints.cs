using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using RachaConta.Api.Dados;
using RachaConta.Api.Grupos;

namespace RachaConta.Api.Saldos;

/// <summary>Saldo em centavos. Positivo: tem a receber. Negativo: deve.</summary>
public record SaldoResponse(Guid UsuarioId, string Nome, long SaldoCentavos);

public static class SaldoEndpoints
{
    public static IEndpointRouteBuilder MapSaldoEndpoints(this IEndpointRouteBuilder app)
    {
        // Só membros do grupo (ver AcessoDeMembros).
        app.MapRotasDoGrupo()
            .MapGet("/saldos", ListarSaldos)
            .WithTags("Saldos")
            .WithSummary("Saldo de cada membro, na ordem em que entraram no grupo")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<Ok<List<SaldoResponse>>> ListarSaldos(Guid id, AppDbContext db, CancellationToken ct)
    {
        var membros = await db.GroupMembers
            .Where(m => m.GroupId == id)
            .OrderBy(m => m.EntrouEm)
            .ThenBy(m => m.UserId)
            .Select(m => new { m.UserId, m.Usuario.Nome })
            .ToListAsync(ct);

        var saldos = await SaldosDoGrupo.CalcularAsync(db, id, membros.Select(m => m.UserId), ct);

        return TypedResults.Ok(membros.Select(m => new SaldoResponse(m.UserId, m.Nome, saldos[m.UserId])).ToList());
    }
}
