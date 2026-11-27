using RachaConta.Domain;

namespace RachaConta.Api.Despesas;

public class Expense
{
    public const int TamanhoMaximoDescricao = 100;

    /// <summary>
    /// R$ 10 milhões. Pega um zero digitado a mais e mantém qualquer soma de despesas muito
    /// longe do limite do <see cref="long"/>.
    /// </summary>
    public const long ValorMaximoCentavos = 1_000_000_000;

    /// <summary>Gerado pelo Npgsql quando a despesa é adicionada ao DbContext (UUID versão 7).</summary>
    public Guid Id { get; set; }

    public Guid GroupId { get; set; }

    public Guid PagoPorId { get; set; }

    public required string Descricao { get; set; }

    /// <summary>Valor total em centavos (R$ 12,50 = 1250). Nunca float ou double.</summary>
    public long ValorCentavos { get; set; }

    public TipoDivisao TipoDivisao { get; set; }

    /// <summary>Dia em que a despesa aconteceu, escolhido por quem lança (sem horário nem fuso).</summary>
    public DateOnly Data { get; set; }

    public DateTime CriadoEm { get; set; }

    /// <summary>A parte de cada participante, já em centavos, qualquer que seja o tipo de divisão.</summary>
    public List<ExpenseShare> Partes { get; set; } = [];
}
