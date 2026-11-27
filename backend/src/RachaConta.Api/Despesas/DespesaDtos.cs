using RachaConta.Domain;

namespace RachaConta.Api.Despesas;

/// <summary>Corpo para lançar ou editar uma despesa. O valor vai em centavos (R$ 12,50 = 1250).</summary>
public record SalvarDespesaRequest(
    string? Descricao, long? ValorCentavos, Guid? PagoPorId, DateOnly? Data, List<Guid>? Participantes);

public record ParteResponse(Guid UsuarioId, long ValorCentavos);

public record DespesaResponse(
    Guid Id,
    string Descricao,
    long ValorCentavos,
    Guid PagoPorId,
    TipoDivisao TipoDivisao,
    DateOnly Data,
    DateTime CriadoEm,
    List<ParteResponse> Partes)
{
    /// <summary>As partes saem na ordem de Id, a mesma usada para distribuir os centavos que sobram.</summary>
    public static DespesaResponse De(Expense despesa) => new(
        despesa.Id,
        despesa.Descricao,
        despesa.ValorCentavos,
        despesa.PagoPorId,
        despesa.TipoDivisao,
        despesa.Data,
        despesa.CriadoEm,
        despesa.Partes.OrderBy(p => p.UserId).Select(p => new ParteResponse(p.UserId, p.ValorCentavos)).ToList());
}
