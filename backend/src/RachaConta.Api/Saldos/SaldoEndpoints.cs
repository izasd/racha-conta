using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using RachaConta.Api.Dados;
using RachaConta.Api.Grupos;
using RachaConta.Domain;

namespace RachaConta.Api.Saldos;

/// <summary>Saldo em centavos. Positivo: tem a receber. Negativo: deve.</summary>
public record SaldoResponse(Guid UsuarioId, string Nome, long SaldoCentavos);

/// <summary>Um pagamento sugerido para acertar as contas: quem paga, quem recebe e quanto, em centavos.</summary>
public record SugestaoResponse(Guid DeId, string DeNome, Guid ParaId, string ParaNome, long ValorCentavos);

public static class SaldoEndpoints
{
    public static IEndpointRouteBuilder MapSaldoEndpoints(this IEndpointRouteBuilder app)
    {
        // Só membros do grupo (ver AcessoDeMembros).
        var grupo = app.MapRotasDoGrupo().WithTags("Saldos");

        grupo.MapGet("/saldos", ListarSaldos)
            .WithSummary("Saldo de cada membro, na ordem em que entraram no grupo")
            .ProducesProblem(StatusCodes.Status404NotFound);

        grupo.MapGet("/sugestoes", ListarSugestoes)
            .WithSummary("Pagamentos que deixam todo mundo quite (quem paga quem), com o menor número que o algoritmo acha")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<Ok<List<SaldoResponse>>> ListarSaldos(Guid id, AppDbContext db, CancellationToken ct)
    {
        var (membros, saldos) = await MembrosESaldosAsync(db, id, ct);

        return TypedResults.Ok(membros.Select(m => new SaldoResponse(m.Id, m.Nome, saldos[m.Id])).ToList());
    }

    private static async Task<Ok<List<SugestaoResponse>>> ListarSugestoes(Guid id, AppDbContext db, CancellationToken ct)
    {
        var (membros, saldos) = await MembrosESaldosAsync(db, id, ct);
        var nomes = membros.ToDictionary(m => m.Id, m => m.Nome);

        var sugestoes = Simplificacao.Simplificar(saldos)
            .Select(p => new SugestaoResponse(p.DeId, nomes[p.DeId], p.ParaId, nomes[p.ParaId], p.ValorCentavos))
            .ToList();

        return TypedResults.Ok(sugestoes);
    }

    private static async Task<(List<(Guid Id, string Nome)> Membros, IReadOnlyDictionary<Guid, long> Saldos)> MembrosESaldosAsync(
        AppDbContext db, Guid grupoId, CancellationToken ct)
    {
        var membros = (await db.GroupMembers
                .Where(m => m.GroupId == grupoId)
                .OrderBy(m => m.EntrouEm)
                .ThenBy(m => m.UserId)
                .Select(m => new { m.UserId, m.Usuario.Nome })
                .ToListAsync(ct))
            .Select(m => (Id: m.UserId, m.Nome))
            .ToList();

        var saldos = await SaldosDoGrupo.CalcularAsync(db, grupoId, membros.Select(m => m.Id), ct);
        return (membros, saldos);
    }
}
