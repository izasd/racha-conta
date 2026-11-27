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
        // Uma consulta só para as despesas e as partes: todas vêm do mesmo instante do banco,
        // então uma edição acontecendo em paralelo não aparece pela metade.
        var despesas = await db.Expenses
            .Where(d => d.GroupId == grupoId)
            .Select(d => new
            {
                d.PagoPorId,
                d.ValorCentavos,
                Partes = d.Partes.Select(p => new { p.UserId, p.ValorCentavos }).ToList(),
            })
            .ToListAsync(ct);

        return CalculoDeSaldos.Calcular(
            membros,
            despesas.Select(d => new DespesaDividida(
                d.PagoPorId, d.ValorCentavos, d.Partes.ToDictionary(p => p.UserId, p => p.ValorCentavos))),
            pagamentos: []); // A API ainda não registra pagamentos entre membros.
    }
}
