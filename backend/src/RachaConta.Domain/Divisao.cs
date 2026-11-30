using System.Diagnostics.CodeAnalysis;
using static RachaConta.Domain.Formatacao;

namespace RachaConta.Domain;

/// <summary>Regras para dividir o valor de uma despesa entre os participantes. Valores sempre em centavos.</summary>
public static class Divisao
{
    /// <summary>
    /// Divide o total em partes iguais. Quando a conta não fecha, os centavos que sobram vão, um
    /// para cada, aos primeiros participantes em ordem de Id. Assim as partes sempre somam o
    /// total e o resultado não muda com a ordem em que os participantes foram informados.
    /// </summary>
    /// <example>R$ 100,00 entre 3 pessoas: 3334 + 3333 + 3333 = 10000.</example>
    public static IReadOnlyDictionary<Guid, long> DividirIgual(long totalCentavos, IReadOnlyCollection<Guid> participantes)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(totalCentavos);

        if (participantes.Count == 0)
        {
            throw new ArgumentException("Informe pelo menos um participante.", nameof(participantes));
        }

        var ordenados = participantes.Order().ToList();
        if (ordenados.Distinct().Count() != ordenados.Count)
        {
            throw new ArgumentException("Um participante não pode aparecer duas vezes.", nameof(participantes));
        }

        var parteBase = totalCentavos / ordenados.Count;
        var sobra = totalCentavos % ordenados.Count;

        return ordenados
            .Select((id, posicao) => (id, valor: parteBase + (posicao < sobra ? 1 : 0)))
            .ToDictionary(parte => parte.id, parte => parte.valor);
    }

    /// <summary>
    /// Usa o valor que cada participante informou. As partes precisam somar exatamente o total;
    /// se não somarem, devolve false e uma mensagem dizendo quanto falta ou passa.
    /// </summary>
    public static bool TentarDividirPorValor(
        long totalCentavos,
        IReadOnlyDictionary<Guid, long> valores,
        [NotNullWhen(true)] out IReadOnlyDictionary<Guid, long>? partes,
        [NotNullWhen(false)] out string? erro)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(totalCentavos);
        partes = null;

        erro = valores switch
        {
            { Count: 0 } => "Escolha pelo menos um participante.",
            _ when valores.Values.Any(valor => valor <= 0) => "Cada parte precisa ser de pelo menos R$ 0,01.",

            // Também impede que a soma de valores absurdos estoure o long.
            _ when valores.Values.Any(valor => valor > totalCentavos) =>
                $"Nenhuma parte pode ser maior que o total da despesa ({Reais(totalCentavos)}).",
            _ => null,
        };

        if (erro is not null)
        {
            return false;
        }

        var soma = valores.Values.Sum();
        if (soma != totalCentavos)
        {
            var diferenca = soma < totalCentavos ? "a menos" : "a mais";
            erro = $"As partes somam {Reais(soma)}, {Reais(Math.Abs(soma - totalCentavos))} {diferenca} " +
                $"que o total da despesa ({Reais(totalCentavos)}).";
            return false;
        }

        partes = valores.ToDictionary();
        return true;
    }
}
