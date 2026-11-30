using System.Globalization;

namespace RachaConta.Domain;

/// <summary>Dinheiro e porcentagem no formato brasileiro, para as mensagens das regras de divisão.</summary>
public static class Formatacao
{
    /// <summary>Centavos como "R$ 1.234,56" (ou "-R$ 0,05" para valores negativos).</summary>
    public static string Reais(long centavos)
    {
        var sinal = centavos < 0 ? "-" : "";

        // Em decimal para o valor absoluto de long.MinValue também caber.
        var absoluto = Math.Abs((decimal)centavos);
        var reais = decimal.Truncate(absoluto / 100).ToString("#,0", CultureInfo.InvariantCulture).Replace(',', '.');

        return $"{sinal}R$ {reais},{absoluto % 100:00}";
    }

    /// <summary>Pontos-base como porcentagem: 3333 vira "33,33%", 5050 vira "50,5%" e 10000 vira "100%".</summary>
    public static string Porcentagem(long pontosBase) =>
        (pontosBase / 100m).ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',') + "%";
}
