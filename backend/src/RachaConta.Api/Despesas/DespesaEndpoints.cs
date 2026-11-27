using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using RachaConta.Api.Dados;
using RachaConta.Api.Grupos;
using RachaConta.Domain;

namespace RachaConta.Api.Despesas;

public static class DespesaEndpoints
{
    public static IEndpointRouteBuilder MapDespesaEndpoints(this IEndpointRouteBuilder app)
    {
        // Só membros do grupo (ver AcessoDeMembros).
        var despesas = app.MapRotasDoGrupo().MapGroup("/despesas").WithTags("Despesas");

        despesas.MapPost("/", LancarDespesa)
            .WithSummary("Lança uma despesa dividida em partes iguais entre os participantes escolhidos")
            .ProducesProblem(StatusCodes.Status404NotFound);

        despesas.MapGet("/", ListarDespesas)
            .WithSummary("Lista as despesas do grupo, da mais recente para a mais antiga")
            .ProducesProblem(StatusCodes.Status404NotFound);

        despesas.MapGet("/{despesaId:guid}", ObterDespesa)
            .WithSummary("Uma despesa e a parte de cada participante")
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<Results<Created<DespesaResponse>, ValidationProblem>> LancarDespesa(
        Guid id, SalvarDespesaRequest requisicao, AppDbContext db, TimeProvider relogio, CancellationToken ct)
    {
        var membros = await MembrosDoGrupoAsync(db, id, ct);
        if (!ValidadorDeDespesa.TentarValidar(requisicao, membros, out var dados, out var erros))
        {
            return TypedResults.ValidationProblem(erros);
        }

        var despesa = new Expense
        {
            GroupId = id,
            Descricao = dados.Descricao,
            CriadoEm = relogio.GetUtcNow().UtcDateTime,
        };
        Aplicar(dados, despesa);

        db.Expenses.Add(despesa);
        await db.SaveChangesAsync(ct);

        return TypedResults.Created($"/api/grupos/{id}/despesas/{despesa.Id}", DespesaResponse.De(despesa));
    }

    private static async Task<Ok<List<DespesaResponse>>> ListarDespesas(Guid id, AppDbContext db, CancellationToken ct)
    {
        var despesas = await db.Expenses
            .AsNoTracking()
            .Include(d => d.Partes)
            .Where(d => d.GroupId == id)
            .OrderByDescending(d => d.Data)
            .ThenByDescending(d => d.CriadoEm)
            .ToListAsync(ct);

        return TypedResults.Ok(despesas.Select(DespesaResponse.De).ToList());
    }

    private static async Task<Results<Ok<DespesaResponse>, ProblemHttpResult>> ObterDespesa(
        Guid id, Guid despesaId, AppDbContext db, CancellationToken ct)
    {
        var despesa = await db.Expenses
            .AsNoTracking()
            .Include(d => d.Partes)
            .FirstOrDefaultAsync(d => d.Id == despesaId && d.GroupId == id, ct);

        return despesa is null ? DespesaNaoEncontrada() : TypedResults.Ok(DespesaResponse.De(despesa));
    }

    private static async Task<HashSet<Guid>> MembrosDoGrupoAsync(AppDbContext db, Guid grupoId, CancellationToken ct) =>
        (await db.GroupMembers.Where(m => m.GroupId == grupoId).Select(m => m.UserId).ToListAsync(ct)).ToHashSet();

    /// <summary>
    /// Copia os dados validados para a despesa e recalcula a parte de cada participante: atualiza
    /// quem continua, remove quem saiu e inclui quem entrou.
    /// </summary>
    private static void Aplicar(DespesaValida dados, Expense despesa)
    {
        despesa.Descricao = dados.Descricao;
        despesa.ValorCentavos = dados.ValorCentavos;
        despesa.PagoPorId = dados.PagoPorId;
        despesa.Data = dados.Data;
        despesa.TipoDivisao = TipoDivisao.Igual;

        var partes = Divisao.DividirIgual(dados.ValorCentavos, dados.Participantes);

        despesa.Partes.RemoveAll(p => !partes.ContainsKey(p.UserId));

        foreach (var (usuarioId, valor) in partes)
        {
            var parte = despesa.Partes.Find(p => p.UserId == usuarioId);
            if (parte is null)
            {
                despesa.Partes.Add(new ExpenseShare { UserId = usuarioId, ValorCentavos = valor });
            }
            else
            {
                parte.ValorCentavos = valor;
            }
        }
    }

    private static ProblemHttpResult DespesaNaoEncontrada() =>
        TypedResults.Problem(
            detail: "Despesa não encontrada.",
            statusCode: StatusCodes.Status404NotFound);
}
