using Microsoft.EntityFrameworkCore;
using RachaConta.Api.Dados;
using RachaConta.Domain;

namespace RachaConta.Api.Saldos;

public static class SaldosDoUsuario
{
    /// <summary>
    /// Saldo do usuário em cada grupo em que ele já lançou, pagou ou recebeu algo, em centavos.
    /// Grupos sem nenhum movimento dele ficam de fora (o saldo é zero).
    /// </summary>
    /// <remarks>
    /// É a mesma regra de <see cref="CalculoDeSaldos"/> (pagou − parte + pagamentos que fez −
    /// pagamentos que recebeu), mas somada no banco, numa consulta só, para listar todos os
    /// grupos sem carregar as despesas de cada um.
    /// </remarks>
    public static async Task<Dictionary<Guid, long>> PorGrupoAsync(AppDbContext db, Guid usuarioId, CancellationToken ct)
    {
        var pagou = db.Expenses
            .Where(d => d.PagoPorId == usuarioId)
            .Select(d => new { d.GroupId, Valor = d.ValorCentavos });

        var parte = db.Expenses
            .SelectMany(d => d.Partes.Where(p => p.UserId == usuarioId), (d, p) => new { d.GroupId, Valor = -p.ValorCentavos });

        var fez = db.Settlements
            .Where(p => p.DeUserId == usuarioId)
            .Select(p => new { p.GroupId, Valor = p.ValorCentavos });

        var recebeu = db.Settlements
            .Where(p => p.ParaUserId == usuarioId)
            .Select(p => new { p.GroupId, Valor = -p.ValorCentavos });

        return await pagou
            .Concat(parte)
            .Concat(fez)
            .Concat(recebeu)
            .GroupBy(m => m.GroupId)
            .Select(g => new { GrupoId = g.Key, Saldo = g.Sum(m => m.Valor) })
            .ToDictionaryAsync(g => g.GrupoId, g => g.Saldo, ct);
    }
}
