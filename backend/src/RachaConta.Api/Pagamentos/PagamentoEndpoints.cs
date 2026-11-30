using Microsoft.AspNetCore.Http.HttpResults;
using RachaConta.Api.Dados;
using RachaConta.Api.Grupos;

namespace RachaConta.Api.Pagamentos;

public static class PagamentoEndpoints
{
    public static IEndpointRouteBuilder MapPagamentoEndpoints(this IEndpointRouteBuilder app)
    {
        // Só membros do grupo (ver AcessoDeMembros).
        app.MapRotasDoGrupo()
            .MapPost("/pagamentos", RegistrarPagamento)
            .WithTags("Pagamentos")
            .WithSummary("Registra que um membro pagou outro, por exemplo a partir de uma sugestão")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<Results<Created<PagamentoResponse>, ValidationProblem>> RegistrarPagamento(
        Guid id, RegistrarPagamentoRequest requisicao, AppDbContext db, TimeProvider relogio, CancellationToken ct)
    {
        var membros = await MembrosDoGrupo.IdsAsync(db, id, ct);
        if (!ValidadorDePagamento.TentarValidar(requisicao, membros, out var dados, out var erros))
        {
            return TypedResults.ValidationProblem(erros);
        }

        var pagamento = new Settlement
        {
            GroupId = id,
            DeUserId = dados.DeId,
            ParaUserId = dados.ParaId,
            ValorCentavos = dados.ValorCentavos,
            Data = dados.Data,
            CriadoEm = relogio.GetUtcNow().UtcDateTime,
        };

        db.Settlements.Add(pagamento);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created((string?)null, PagamentoResponse.De(pagamento));
    }
}
