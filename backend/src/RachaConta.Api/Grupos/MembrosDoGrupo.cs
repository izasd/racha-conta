using Microsoft.EntityFrameworkCore;
using RachaConta.Api.Dados;

namespace RachaConta.Api.Grupos;

public static class MembrosDoGrupo
{
    /// <summary>Ids dos membros atuais do grupo, para validar quem paga, recebe ou participa.</summary>
    public static async Task<HashSet<Guid>> IdsAsync(AppDbContext db, Guid grupoId, CancellationToken ct) =>
        (await db.GroupMembers.Where(m => m.GroupId == grupoId).Select(m => m.UserId).ToListAsync(ct)).ToHashSet();
}
