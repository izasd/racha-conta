using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using RachaConta.Api.Dados;
using RachaConta.Api.Grupos;

namespace RachaConta.Api.Despesas;

public static class DespesaEndpoints
{
    public static IEndpointRouteBuilder MapDespesaEndpoints(this IEndpointRouteBuilder app)
    {
        // Só membros do grupo (ver AcessoDeMembros).
        var despesas = app.MapRotasDoGrupo().MapGroup("/despesas").WithTags("Despesas");

        despesas.MapPost("/", LancarDespesa)
            .WithSummary("Lança uma despesa e a divide entre os participantes: em partes iguais, por valor ou por porcentagem")
            .ProducesProblem(StatusCodes.Status404NotFound);

        despesas.MapGet("/", ListarDespesas)
            .WithSummary("Lista as despesas do grupo, da mais recente para a mais antiga")
            .ProducesProblem(StatusCodes.Status404NotFound);

        despesas.MapGet("/{despesaId:guid}", ObterDespesa)
            .WithSummary("Uma despesa e a parte de cada participante")
            .ProducesProblem(StatusCodes.Status404NotFound);

        despesas.MapPut("/{despesaId:guid}", EditarDespesa)
            .WithSummary("Substitui os dados da despesa e recalcula a parte de cada participante")
            .ProducesProblem(StatusCodes.Status404NotFound);

        despesas.MapDelete("/{despesaId:guid}", RemoverDespesa)
            .WithSummary("Remove a despesa e as partes dela")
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

    private static async Task<Results<Ok<DespesaResponse>, ValidationProblem, ProblemHttpResult>> EditarDespesa(
        Guid id, Guid despesaId, SalvarDespesaRequest requisicao, AppDbContext db, CancellationToken ct)
    {
        await using var transacao = await db.Database.BeginTransactionAsync(ct);

        // Trava a despesa até o fim da transação. Duas edições da mesma despesa ao mesmo tempo
        // passam a acontecer uma depois da outra, e a segunda já lê as partes que a primeira
        // gravou. Sem a trava, a segunda regravaria partes antigas por cima das novas, e elas
        // deixariam de somar o total.
        await db.Database.ExecuteSqlAsync(
            $"""SELECT 1 FROM "Expenses" WHERE "Id" = {despesaId} FOR UPDATE""", ct);

        var despesa = await db.Expenses
            .Include(d => d.Partes)
            .FirstOrDefaultAsync(d => d.Id == despesaId && d.GroupId == id, ct);

        if (despesa is null)
        {
            return DespesaNaoEncontrada();
        }

        var membros = await MembrosDoGrupoAsync(db, id, ct);
        if (!ValidadorDeDespesa.TentarValidar(requisicao, membros, out var dados, out var erros))
        {
            return TypedResults.ValidationProblem(erros);
        }

        Aplicar(dados, despesa);
        await db.SaveChangesAsync(ct);
        await transacao.CommitAsync(ct);

        return TypedResults.Ok(DespesaResponse.De(despesa));
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> RemoverDespesa(
        Guid id, Guid despesaId, AppDbContext db, CancellationToken ct)
    {
        // As partes são apagadas em cascata pelo banco.
        var removidas = await db.Expenses
            .Where(d => d.Id == despesaId && d.GroupId == id)
            .ExecuteDeleteAsync(ct);

        return removidas == 0 ? DespesaNaoEncontrada() : TypedResults.NoContent();
    }

    private static async Task<HashSet<Guid>> MembrosDoGrupoAsync(AppDbContext db, Guid grupoId, CancellationToken ct) =>
        (await db.GroupMembers.Where(m => m.GroupId == grupoId).Select(m => m.UserId).ToListAsync(ct)).ToHashSet();

    /// <summary>
    /// Copia os dados validados para a despesa e grava a parte de cada participante: atualiza quem
    /// continua, remove quem saiu e inclui quem entrou.
    /// </summary>
    private static void Aplicar(DespesaValida dados, Expense despesa)
    {
        despesa.Descricao = dados.Descricao;
        despesa.ValorCentavos = dados.ValorCentavos;
        despesa.PagoPorId = dados.PagoPorId;
        despesa.Data = dados.Data;
        despesa.TipoDivisao = dados.TipoDivisao;

        despesa.Partes.RemoveAll(p => !dados.Partes.ContainsKey(p.UserId));

        foreach (var (usuarioId, valor) in dados.Partes)
        {
            // Só a divisão por porcentagem guarda a porcentagem; nas outras ela fica vazia, inclusive
            // quando uma despesa que era por porcentagem é editada para outra forma.
            int? pontosBase = dados.PontosBase is null ? null : dados.PontosBase[usuarioId];

            var parte = despesa.Partes.Find(p => p.UserId == usuarioId);
            if (parte is null)
            {
                despesa.Partes.Add(new ExpenseShare { UserId = usuarioId, ValorCentavos = valor, PontosBase = pontosBase });
            }
            else
            {
                parte.ValorCentavos = valor;
                parte.PontosBase = pontosBase;
            }
        }
    }

    private static ProblemHttpResult DespesaNaoEncontrada() =>
        TypedResults.Problem(
            detail: "Despesa não encontrada.",
            statusCode: StatusCodes.Status404NotFound);
}
