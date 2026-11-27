namespace RachaConta.Domain;

/// <summary>Uma despesa já dividida: quem pagou, o total e a parte de cada participante, em centavos.</summary>
public record DespesaDividida(Guid PagoPorId, long ValorCentavos, IReadOnlyDictionary<Guid, long> Partes);

/// <summary>Dinheiro que um membro passou para outro para acertar as contas, em centavos.</summary>
public record Pagamento(Guid DeId, Guid ParaId, long ValorCentavos);

public static class CalculoDeSaldos
{
    /// <summary>
    /// Saldo de cada pessoa, em centavos:
    /// o que pagou nas despesas − a parte dela nas despesas + pagamentos que fez − pagamentos que recebeu.
    /// Positivo: tem a receber. Negativo: deve.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Pagar uma dívida conta como pagar uma despesa só do outro: quem paga ganha crédito e quem
    /// recebe perde. Assim, se o Bruno deve 50 à Ana e paga os 50, os dois ficam com zero.
    /// </para>
    /// <para>
    /// Todo centavo que entra no saldo de alguém sai do saldo de outra pessoa, então a soma dos
    /// saldos do grupo é sempre zero. Isso depende de as partes de cada despesa somarem o total:
    /// se não somarem, há um bug em outro lugar, e o cálculo para com uma exceção em vez de
    /// mostrar saldos errados.
    /// </para>
    /// </remarks>
    /// <param name="membros">Todos aparecem no resultado, mesmo sem despesas (com saldo zero).</param>
    public static IReadOnlyDictionary<Guid, long> Calcular(
        IEnumerable<Guid> membros, IEnumerable<DespesaDividida> despesas, IEnumerable<Pagamento> pagamentos)
    {
        var saldos = membros.Distinct().ToDictionary(id => id, _ => 0L);

        foreach (var despesa in despesas)
        {
            if (despesa.Partes.Values.Any(parte => parte < 0))
            {
                throw new ArgumentException("Uma despesa tem parte negativa.", nameof(despesas));
            }

            var somaDasPartes = despesa.Partes.Values.Sum();
            if (somaDasPartes != despesa.ValorCentavos)
            {
                throw new ArgumentException(
                    $"As partes de uma despesa somam {somaDasPartes} centavos, mas o total dela é {despesa.ValorCentavos}.",
                    nameof(despesas));
            }

            Somar(saldos, despesa.PagoPorId, despesa.ValorCentavos);

            foreach (var (participante, parte) in despesa.Partes)
            {
                Somar(saldos, participante, -parte);
            }
        }

        foreach (var pagamento in pagamentos)
        {
            if (pagamento.ValorCentavos <= 0)
            {
                throw new ArgumentException("Um pagamento precisa ter valor positivo.", nameof(pagamentos));
            }

            if (pagamento.DeId == pagamento.ParaId)
            {
                throw new ArgumentException("Um pagamento precisa ser entre duas pessoas diferentes.", nameof(pagamentos));
            }

            Somar(saldos, pagamento.DeId, pagamento.ValorCentavos);
            Somar(saldos, pagamento.ParaId, -pagamento.ValorCentavos);
        }

        return saldos;
    }

    // Quem aparece numa despesa ou pagamento sem estar entre os membros também entra no
    // resultado; deixá-lo de fora faria a soma dos saldos deixar de ser zero.
    private static void Somar(Dictionary<Guid, long> saldos, Guid pessoa, long valor) =>
        saldos[pessoa] = checked(saldos.GetValueOrDefault(pessoa) + valor);
}
