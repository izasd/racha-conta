using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using RachaConta.Api.Dados;
using RachaConta.Api.Grupos;

namespace RachaConta.Api.Atividades;

public enum TipoDeAtividade
{
    Despesa,
    Pagamento,
}

/// <summary>
/// Uma linha do histórico do grupo. Numa despesa, "de" é quem pagou e há descrição; num
/// pagamento, "de" pagou a "para". O valor é em centavos.
/// </summary>
public record AtividadeResponse(
    TipoDeAtividade Tipo,
    Guid Id,
    DateOnly Data,
    DateTime CriadoEm,
    long ValorCentavos,
    string? Descricao,
    Guid DeId,
    string DeNome,
    Guid? ParaId,
    string? ParaNome);

public static class AtividadeEndpoints
{
    public static IEndpointRouteBuilder MapAtividadeEndpoints(this IEndpointRouteBuilder app)
    {
        // Só membros do grupo (ver AcessoDeMembros).
        app.MapRotasDoGrupo()
            .MapGet("/atividades", ListarAtividades)
            .WithTags("Atividades")
            .WithSummary("Histórico de despesas e pagamentos do grupo, do mais recente para o mais antigo")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<Ok<List<AtividadeResponse>>> ListarAtividades(Guid id, AppDbContext db, CancellationToken ct)
    {
        var despesas = await (
                from d in db.Expenses
                where d.GroupId == id
                join quemPagou in db.Users on d.PagoPorId equals quemPagou.Id
                select new AtividadeResponse(
                    TipoDeAtividade.Despesa, d.Id, d.Data, d.CriadoEm, d.ValorCentavos,
                    d.Descricao, d.PagoPorId, quemPagou.Nome, null, null))
            .ToListAsync(ct);

        var pagamentos = await (
                from p in db.Settlements
                where p.GroupId == id
                join de in db.Users on p.DeUserId equals de.Id
                join para in db.Users on p.ParaUserId equals para.Id
                select new AtividadeResponse(
                    TipoDeAtividade.Pagamento, p.Id, p.Data, p.CriadoEm, p.ValorCentavos,
                    null, p.DeUserId, de.Nome, p.ParaUserId, para.Nome))
            .ToListAsync(ct);

        // A data é a que a pessoa escolheu; no mesmo dia, vale a ordem em que foram registrados.
        var atividades = despesas
            .Concat(pagamentos)
            .OrderByDescending(a => a.Data)
            .ThenByDescending(a => a.CriadoEm)
            .ToList();

        return TypedResults.Ok(atividades);
    }
}
