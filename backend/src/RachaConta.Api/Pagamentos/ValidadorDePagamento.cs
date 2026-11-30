using System.Diagnostics.CodeAnalysis;
using RachaConta.Api.Despesas;

namespace RachaConta.Api.Pagamentos;

public record PagamentoValido(Guid DeId, Guid ParaId, long ValorCentavos, DateOnly Data);

public static class ValidadorDePagamento
{
    /// <summary>
    /// Confere a requisição contra os membros atuais do grupo. Quando algo está errado, devolve
    /// false e os erros por campo, no formato do ValidationProblem.
    /// </summary>
    /// <remarks>
    /// Um pagamento maior que a dívida é aceito: quem pagou a mais passa a ter a receber. Também
    /// vale entre quem não tem dívida nenhuma (um empréstimo, por exemplo).
    /// </remarks>
    public static bool TentarValidar(
        RegistrarPagamentoRequest requisicao,
        IReadOnlySet<Guid> membrosDoGrupo,
        [NotNullWhen(true)] out PagamentoValido? pagamento,
        out Dictionary<string, string[]> erros)
    {
        pagamento = null;
        erros = [];

        if (requisicao.DeId is not Guid deId || !membrosDoGrupo.Contains(deId))
        {
            erros["deId"] = ["Informe quem pagou. A pessoa precisa ser membro do grupo."];
        }

        if (requisicao.ParaId is not Guid paraId || !membrosDoGrupo.Contains(paraId))
        {
            erros["paraId"] = ["Informe quem recebeu. A pessoa precisa ser membro do grupo."];
        }
        else if (paraId == requisicao.DeId)
        {
            erros["paraId"] = ["Quem recebe precisa ser outra pessoa, e não quem pagou."];
        }

        if (requisicao.ValorCentavos is not (> 0 and <= Expense.ValorMaximoCentavos))
        {
            erros["valorCentavos"] = ["Informe um valor em centavos, de 1 (R$ 0,01) a 1000000000 (R$ 10.000.000,00)."];
        }

        if (requisicao.Data is null)
        {
            erros["data"] = ["Informe a data do pagamento (AAAA-MM-DD)."];
        }

        if (erros.Count > 0)
        {
            return false;
        }

        pagamento = new PagamentoValido(
            requisicao.DeId!.Value, requisicao.ParaId!.Value, requisicao.ValorCentavos!.Value, requisicao.Data!.Value);
        return true;
    }
}
