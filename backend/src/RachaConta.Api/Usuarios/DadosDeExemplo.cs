using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using RachaConta.Api.Dados;
using RachaConta.Api.Despesas;
using RachaConta.Api.Grupos;
using RachaConta.Api.Pagamentos;
using RachaConta.Domain;

namespace RachaConta.Api.Usuarios;

/// <summary>Um grupo pronto, com as despesas e os pagamentos dele, ainda fora do banco.</summary>
public record GrupoDeExemplo(Group Grupo, List<Expense> Despesas, List<Settlement> Pagamentos);

/// <summary>
/// Cria contas de visitante, para quem quer conhecer o app sem se cadastrar. Cada visitante
/// ganha o grupo "Viagem para Floripa" com três amigos fictícios, despesas nas três formas de
/// divisão e um pagamento já feito. As contas são apagadas pela <see cref="LimpezaDeVisitantes"/>.
/// </summary>
public static class DadosDeExemplo
{
    public const string NomeDoVisitante = "Visitante";
    public const string NomeDoGrupo = "Viagem para Floripa";

    public static async Task<User> CriarVisitanteAsync(
        AppDbContext db, IPasswordHasher<User> hasher, DateTime agora, CancellationToken ct)
    {
        User NovaConta(string nome) => new()
        {
            // O Id vem pronto (e não do banco) para as despesas poderem ser divididas antes de salvar.
            Id = Guid.CreateVersion7(),
            Nome = nome,
            Email = $"visitante-{Guid.NewGuid():N}@visitante.invalid",
            SenhaHash = string.Empty,
            CriadoEm = agora,
            EhVisitante = true,
        };

        var visitante = NovaConta(NomeDoVisitante);
        var bruno = NovaConta("Bruno");
        var carla = NovaConta("Carla");
        var diego = NovaConta("Diego");
        User[] contas = [visitante, bruno, carla, diego];

        // Uma senha aleatória que ninguém conhece: as contas só são usadas pelo token devolvido
        // agora. O mesmo hash serve para as quatro, porque calcular um custa caro de propósito.
        var senhaHash = hasher.HashPassword(visitante, Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
        foreach (var conta in contas)
        {
            conta.SenhaHash = senhaHash;
        }

        var exemplo = MontarGrupo(visitante.Id, bruno.Id, carla.Id, diego.Id, agora);

        db.Users.AddRange(contas);
        db.Groups.Add(exemplo.Grupo);
        db.Expenses.AddRange(exemplo.Despesas);
        db.Settlements.AddRange(exemplo.Pagamentos);

        // Um SaveChanges só: ou a conta de exemplo entra inteira no banco, ou nada entra.
        await db.SaveChangesAsync(ct);

        return visitante;
    }

    /// <summary>
    /// A viagem, do ponto de vista de quem visita: o Bruno pagou a casa e ainda tem muito a
    /// receber; o visitante pagou o mercado e o barco, mas no fim deve ao Bruno. Assim a tela
    /// mostra os dois lados (quem deve e quem recebe) e há um pagamento para registrar.
    /// </summary>
    public static GrupoDeExemplo MontarGrupo(Guid visitante, Guid bruno, Guid carla, Guid diego, DateTime agora)
    {
        var inicio = agora.AddDays(-14);
        var todos = new[] { visitante, bruno, carla, diego };

        var grupo = new Group
        {
            Id = Guid.CreateVersion7(),
            Nome = NomeDoGrupo,
            CriadoPorId = visitante,
            CodigoConvite = GeradorDeConvite.Gerar(),
            CriadoEm = inicio,
            Membros = todos
                .Select((id, i) => new GroupMember { UserId = id, EntrouEm = inicio.AddMinutes(i * 7) })
                .ToList(),
        };

        // Despesas do mesmo dia aparecem no histórico na ordem em que foram lançadas.
        var ordem = 0;

        Expense Despesa(int diasAtras, string descricao, long valor, Guid pagoPor, TipoDivisao tipo,
            IReadOnlyDictionary<Guid, long> partes, IReadOnlyDictionary<Guid, int>? pontosBase = null) => new()
        {
            Id = Guid.CreateVersion7(),
            GroupId = grupo.Id,
            PagoPorId = pagoPor,
            Descricao = descricao,
            ValorCentavos = valor,
            TipoDivisao = tipo,
            Data = DateOnly.FromDateTime(agora.AddDays(-diasAtras)),
            CriadoEm = agora.AddDays(-diasAtras).AddMinutes(ordem++),
            Partes = partes
                .Select(p => new ExpenseShare { UserId = p.Key, ValorCentavos = p.Value, PontosBase = pontosBase?[p.Key] })
                .ToList(),
        };

        var gasolina = new Dictionary<Guid, int> { [carla] = 4_000, [visitante] = 2_000, [bruno] = 2_000, [diego] = 2_000 };
        var jantar = new Dictionary<Guid, long> { [visitante] = 9_850, [bruno] = 12_630, [carla] = 8_400, [diego] = 10_400 };

        var despesas = new List<Expense>
        {
            Despesa(12, "Casa na Lagoa da Conceição", 240_000, bruno, TipoDivisao.Igual,
                Divisao.DividirIgual(240_000, todos)),
            Despesa(12, "Gasolina", 31_800, carla, TipoDivisao.PorPorcentagem,
                PorPorcentagem(31_800, gasolina), gasolina),
            Despesa(11, "Mercado", 38_745, visitante, TipoDivisao.Igual,
                Divisao.DividirIgual(38_745, todos)),
            Despesa(9, "Passeio de barco no Campeche", 27_000, visitante, TipoDivisao.Igual,
                Divisao.DividirIgual(27_000, [visitante, bruno, carla])),
            Despesa(8, "Jantar no Ribeirão da Ilha", 41_280, diego, TipoDivisao.PorValor,
                PorValor(41_280, jantar)),
        };

        var pagamentos = new List<Settlement>
        {
            new()
            {
                Id = Guid.CreateVersion7(),
                GroupId = grupo.Id,
                DeUserId = diego,
                ParaUserId = bruno,
                ValorCentavos = 20_000,
                Data = DateOnly.FromDateTime(agora.AddDays(-3)),
                CriadoEm = agora.AddDays(-3),
            },
        };

        return new GrupoDeExemplo(grupo, despesas, pagamentos);
    }

    private static IReadOnlyDictionary<Guid, long> PorValor(long total, IReadOnlyDictionary<Guid, long> valores) =>
        Divisao.TentarDividirPorValor(total, valores, out var partes, out var erro)
            ? partes
            : throw new InvalidOperationException(erro);

    private static IReadOnlyDictionary<Guid, long> PorPorcentagem(long total, IReadOnlyDictionary<Guid, int> pontosBase) =>
        Divisao.TentarDividirPorPorcentagem(total, pontosBase, out var partes, out var erro)
            ? partes
            : throw new InvalidOperationException(erro);
}
