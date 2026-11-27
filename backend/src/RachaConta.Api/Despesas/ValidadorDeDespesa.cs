using System.Diagnostics.CodeAnalysis;

namespace RachaConta.Api.Despesas;

/// <summary>Dados de uma despesa já conferidos: descrição aparada e participantes sem repetição.</summary>
public record DespesaValida(
    string Descricao, long ValorCentavos, Guid PagoPorId, DateOnly Data, IReadOnlyCollection<Guid> Participantes);

public static class ValidadorDeDespesa
{
    /// <summary>
    /// Confere a requisição contra os membros atuais do grupo. Quando algo está errado, devolve
    /// false e os erros por campo, no formato do ValidationProblem.
    /// </summary>
    public static bool TentarValidar(
        SalvarDespesaRequest requisicao,
        IReadOnlySet<Guid> membrosDoGrupo,
        [NotNullWhen(true)] out DespesaValida? despesa,
        out Dictionary<string, string[]> erros)
    {
        despesa = null;
        erros = [];

        var descricao = requisicao.Descricao?.Trim();
        if (descricao is not { Length: > 0 and <= Expense.TamanhoMaximoDescricao })
        {
            erros["descricao"] = [$"Informe uma descrição com até {Expense.TamanhoMaximoDescricao} caracteres."];
        }

        if (requisicao.ValorCentavos is not (> 0 and <= Expense.ValorMaximoCentavos))
        {
            erros["valorCentavos"] = ["Informe um valor em centavos, de 1 (R$ 0,01) a 1000000000 (R$ 10.000.000,00)."];
        }

        if (requisicao.PagoPorId is not Guid pagoPorId || !membrosDoGrupo.Contains(pagoPorId))
        {
            erros["pagoPorId"] = ["Informe quem pagou. A pessoa precisa ser membro do grupo."];
        }

        if (requisicao.Data is null)
        {
            erros["data"] = ["Informe a data da despesa (AAAA-MM-DD)."];
        }

        // Repetir um participante não muda nada: cada um entra uma vez na divisão.
        var participantes = requisicao.Participantes?.Distinct().ToList() ?? [];
        if (participantes.Count == 0)
        {
            erros["participantes"] = ["Escolha pelo menos um participante."];
        }
        else if (!participantes.All(membrosDoGrupo.Contains))
        {
            erros["participantes"] = ["Todos os participantes precisam ser membros do grupo."];
        }

        if (erros.Count > 0)
        {
            return false;
        }

        despesa = new DespesaValida(
            descricao!, requisicao.ValorCentavos!.Value, requisicao.PagoPorId!.Value, requisicao.Data!.Value, participantes);
        return true;
    }
}
