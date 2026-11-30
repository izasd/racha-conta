namespace RachaConta.Api.Pagamentos;

/// <summary>
/// Corpo para registrar um pagamento. Os campos deId, paraId e valorCentavos são os mesmos de uma
/// sugestão, para o frontend registrar a sugestão com um clique.
/// </summary>
public record RegistrarPagamentoRequest(Guid? DeId, Guid? ParaId, long? ValorCentavos, DateOnly? Data);

public record PagamentoResponse(Guid Id, Guid DeId, Guid ParaId, long ValorCentavos, DateOnly Data, DateTime CriadoEm)
{
    public static PagamentoResponse De(Settlement pagamento) => new(
        pagamento.Id, pagamento.DeUserId, pagamento.ParaUserId, pagamento.ValorCentavos, pagamento.Data, pagamento.CriadoEm);
}
