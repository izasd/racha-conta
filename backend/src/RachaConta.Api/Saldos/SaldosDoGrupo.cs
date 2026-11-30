using Microsoft.EntityFrameworkCore;
using RachaConta.Api.Dados;
using RachaConta.Domain;

namespace RachaConta.Api.Saldos;

public static class SaldosDoGrupo
{
    /// <summary>Saldo de cada membro do grupo, em centavos (ver <see cref="CalculoDeSaldos"/>).</summary>
    public static async Task<IReadOnlyDictionary<Guid, long>> CalcularAsync(
        AppDbContext db, Guid grupoId, IEnumerable<Guid> membros, CancellationToken ct)
    {
        // Cada despesa vem inteira, com as partes, numa consulta só: uma edição acontecendo em
        // paralelo nunca aparece pela metade, e as partes sempre somam o total.
        var despesas = await db.Expenses
            .Where(d => d.GroupId == grupoId)
            .Select(d => new
            {
                d.PagoPorId,
                d.ValorCentavos,
                Partes = d.Partes.Select(p => new { p.UserId, p.ValorCentavos }).ToList(),
            })
            .ToListAsync(ct);

        var pagamentos = await db.Settlements
            .Where(p => p.GroupId == grupoId)
            .Select(p => new Pagamento(p.DeUserId, p.ParaUserId, p.ValorCentavos))
            .ToListAsync(ct);

        return CalculoDeSaldos.Calcular(
            membros,
            despesas.Select(d => new DespesaDividida(
                d.PagoPorId, d.ValorCentavos, d.Partes.ToDictionary(p => p.UserId, p => p.ValorCentavos))),
            pagamentos);
    }
}
