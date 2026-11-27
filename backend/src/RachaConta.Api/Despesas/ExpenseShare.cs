namespace RachaConta.Api.Despesas;

/// <summary>
/// Quanto um participante deve de uma despesa, em centavos. Guarda o valor final, e não a regra
/// usada para chegar nele, para o cálculo de saldos não precisar saber como a despesa foi dividida.
/// A chave é o par (ExpenseId, UserId).
/// </summary>
public class ExpenseShare
{
    public Guid ExpenseId { get; set; }

    public Guid UserId { get; set; }

    public long ValorCentavos { get; set; }
}
