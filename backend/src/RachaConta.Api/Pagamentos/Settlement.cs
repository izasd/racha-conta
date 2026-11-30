namespace RachaConta.Api.Pagamentos;

/// <summary>Dinheiro que um membro passou para outro para acertar as contas do grupo.</summary>
public class Settlement
{
    /// <summary>Gerado pelo Npgsql quando o pagamento é adicionado ao DbContext (UUID versão 7).</summary>
    public Guid Id { get; set; }

    public Guid GroupId { get; set; }

    /// <summary>Quem pagou: o saldo dessa pessoa sobe (ela deve menos ou passa a ter a receber).</summary>
    public Guid DeUserId { get; set; }

    /// <summary>Quem recebeu: o saldo dessa pessoa desce.</summary>
    public Guid ParaUserId { get; set; }

    /// <summary>Valor em centavos (R$ 12,50 = 1250).</summary>
    public long ValorCentavos { get; set; }

    /// <summary>Dia do pagamento, escolhido por quem registra (sem horário nem fuso).</summary>
    public DateOnly Data { get; set; }

    public DateTime CriadoEm { get; set; }
}
