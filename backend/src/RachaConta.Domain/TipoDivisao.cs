namespace RachaConta.Domain;

/// <summary>Como o valor de uma despesa foi dividido entre os participantes.</summary>
public enum TipoDivisao
{
    /// <summary>Partes iguais (ver <see cref="Divisao.DividirIgual"/>).</summary>
    Igual,

    /// <summary>Cada um informa quanto deve, em centavos (ver <see cref="Divisao.TentarDividirPorValor"/>).</summary>
    PorValor,

    /// <summary>Cada um informa uma porcentagem do total (ver <see cref="Divisao.TentarDividirPorPorcentagem"/>).</summary>
    PorPorcentagem,
}
