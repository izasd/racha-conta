using RachaConta.Domain;

namespace RachaConta.Api.Despesas;

/// <summary>
/// Um participante da despesa. Na divisão igual vai só o usuarioId; por valor, também o
/// valorCentavos; por porcentagem, também a porcentagem (de 0.01 a 100, com até duas casas).
/// </summary>
public record ParticipanteRequest(Guid? UsuarioId, long? ValorCentavos, decimal? Porcentagem);

/// <summary>
/// Corpo para lançar ou editar uma despesa. O valor vai em centavos (R$ 12,50 = 1250). Sem
/// tipoDivisao, a despesa é dividida em partes iguais.
/// </summary>
public record SalvarDespesaRequest(
    string? Descricao,
    long? ValorCentavos,
    Guid? PagoPorId,
    DateOnly? Data,
    TipoDivisao? TipoDivisao,
    List<ParticipanteRequest>? Participantes);

/// <summary>A parte de um participante. A porcentagem só vem nas despesas divididas por porcentagem.</summary>
public record ParteResponse(Guid UsuarioId, long ValorCentavos, decimal? Porcentagem);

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
    /// <summary>As partes saem na ordem de Id, a mesma usada para desempatar os centavos que sobram.</summary>
    public static DespesaResponse De(Expense despesa) => new(
        despesa.Id,
        despesa.Descricao,
        despesa.ValorCentavos,
        despesa.PagoPorId,
        despesa.TipoDivisao,
        despesa.Data,
        despesa.CriadoEm,
        despesa.Partes
            .OrderBy(p => p.UserId)
            .Select(p => new ParteResponse(p.UserId, p.ValorCentavos, p.PontosBase / 100m))
            .ToList());
}
