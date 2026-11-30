using System.Diagnostics.CodeAnalysis;
using static RachaConta.Domain.Formatacao;

namespace RachaConta.Domain;

/// <summary>Regras para dividir o valor de uma despesa entre os participantes. Valores sempre em centavos.</summary>
public static class Divisao
{
    /// <summary>100% em pontos-base. Um ponto-base é 0,01%, então 33,33% são 3333 pontos-base.</summary>
    public const int CemPorCento = 10_000;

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

    /// <summary>
    /// Divide o total pela porcentagem de cada participante, em pontos-base (inteiros, sem
    /// ponto flutuante). As porcentagens precisam somar exatamente 100%.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Cada parte é arredondada para baixo, o que perde menos de um centavo por pessoa. Os centavos
    /// perdidos voltam, um para cada, para quem perdeu mais no arredondamento (método do maior
    /// resto); no empate, para os primeiros em ordem de Id. Assim as partes sempre somam o total,
    /// cada uma fica a menos de um centavo do valor exato, e o resultado é sempre o mesmo.
    /// </para>
    /// <para>
    /// Na <see cref="DividirIgual"/> todos perdem o mesmo no arredondamento, então só o desempate
    /// por Id conta: é a mesma regra. Aqui a ordem de Id sozinha não bastaria: ela daria o centavo
    /// a quem tem parte exata (R$ 20,00 viraria R$ 20,01) enquanto outro, que perdeu quase um
    /// centavo inteiro, ficaria sem ele.
    /// </para>
    /// </remarks>
    /// <example>R$ 100,01 com 50% e 50%: 5001 + 5000 (empate, o centavo vai para o primeiro Id).</example>
    public static bool TentarDividirPorPorcentagem(
        long totalCentavos,
        IReadOnlyDictionary<Guid, int> pontosBase,
        [NotNullWhen(true)] out IReadOnlyDictionary<Guid, long>? partes,
        [NotNullWhen(false)] out string? erro)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(totalCentavos);
        partes = null;

        erro = pontosBase switch
        {
            { Count: 0 } => "Escolha pelo menos um participante.",
            _ when pontosBase.Values.Any(p => p is <= 0 or > CemPorCento) =>
                "Cada porcentagem precisa ser maior que 0% e no máximo 100%.",
            _ => null,
        };

        if (erro is not null)
        {
            return false;
        }

        var soma = pontosBase.Values.Sum(p => (long)p);
        if (soma != CemPorCento)
        {
            var diferenca = soma < CemPorCento ? "a menos" : "a mais";
            erro = $"As porcentagens somam {Porcentagem(soma)}, {Porcentagem(Math.Abs(soma - CemPorCento))} {diferenca} que 100%.";
            return false;
        }

        var calculadas = pontosBase
            .Select(p =>
            {
                var produto = checked(totalCentavos * p.Value);
                return (Id: p.Key, ArredondadaParaBaixo: produto / CemPorCento, Resto: produto % CemPorCento);
            })
            .ToList();

        var sobra = totalCentavos - calculadas.Sum(c => c.ArredondadaParaBaixo);

        var recebemUmCentavo = calculadas
            .OrderByDescending(c => c.Resto)
            .ThenBy(c => c.Id)
            .Take((int)sobra) // Menos de um centavo por participante, então cabe em int.
            .Select(c => c.Id)
            .ToHashSet();

        partes = calculadas.ToDictionary(
            c => c.Id,
            c => c.ArredondadaParaBaixo + (recebemUmCentavo.Contains(c.Id) ? 1 : 0));
        return true;
    }
}
