using Microsoft.EntityFrameworkCore;
using RachaConta.Api.Dados;

namespace RachaConta.Api.Usuarios;

/// <summary>
/// Apaga, ao iniciar e depois a cada hora, as contas de visitante criadas há mais de 24 horas,
/// junto com os grupos que elas criaram.
/// </summary>
/// <remarks>
/// As chaves estrangeiras para usuários não apagam em cascata, então os grupos vão primeiro (e
/// o banco leva junto membros, despesas e pagamentos deles). Depois disso nada mais aponta para
/// essas contas, porque visitantes não entram em outros grupos e ninguém entra nos grupos deles
/// (ver <see cref="Grupos.GrupoEndpoints"/>).
/// </remarks>
public class LimpezaDeVisitantes(
    IServiceScopeFactory scopeFactory, TimeProvider relogio, ILogger<LimpezaDeVisitantes> logger) : BackgroundService
{
    /// <summary>Tempo de vida de uma conta de visitante; maior que a validade do token (8 horas).</summary>
    public static readonly TimeSpan Validade = TimeSpan.FromHours(24);

    private static readonly TimeSpan Intervalo = TimeSpan.FromHours(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Intervalo, relogio);

        try
        {
            do
            {
                await ApagarExpiradasAsync(stoppingToken);
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // A aplicação está encerrando.
        }
    }

    private async Task ApagarExpiradasAsync(CancellationToken ct)
    {
        // Um erro aqui (ex.: banco fora do ar) não pode derrubar a API: tenta de novo na próxima hora.
        try
        {
            await using var escopo = scopeFactory.CreateAsyncScope();
            var db = escopo.ServiceProvider.GetRequiredService<AppDbContext>();

            var apagadas = await ApagarExpiradasAsync(db, relogio.GetUtcNow().UtcDateTime, ct);

            if (apagadas > 0)
            {
                logger.LogInformation("{Quantidade} contas de visitante expiradas foram apagadas.", apagadas);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Falha ao apagar as contas de visitante expiradas.");
        }
    }

    /// <summary>
    /// Apaga as contas de visitante criadas antes de <paramref name="agora"/> menos a validade, e
    /// os grupos delas, numa transação. Devolve quantas contas foram apagadas. Separado do serviço
    /// para os testes rodarem a limpeza sem esperar.
    /// </summary>
    public static async Task<int> ApagarExpiradasAsync(AppDbContext db, DateTime agora, CancellationToken ct)
    {
        var limite = agora - Validade;
        var expiradas = db.Users.Where(u => u.EhVisitante && u.CriadoEm < limite);

        await using var transacao = await db.Database.BeginTransactionAsync(ct);

        await db.Groups
            .Where(g => expiradas.Any(u => u.Id == g.CriadoPorId))
            .ExecuteDeleteAsync(ct);

        var apagadas = await expiradas.ExecuteDeleteAsync(ct);

        await transacao.CommitAsync(ct);
        return apagadas;
    }
}
