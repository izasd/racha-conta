namespace RachaConta.Domain;

public static class Simplificacao
{
    /// <summary>
    /// Transforma os saldos do grupo numa lista curta de pagamentos que deixa todo mundo quite.
    /// Algoritmo guloso: o maior devedor paga ao maior credor o menor dos dois valores, e isso se
    /// repete até zerar todos os saldos.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Cada pagamento zera pelo menos uma pessoa, então nunca passa de n − 1 pagamentos para n
    /// pessoas com saldo diferente de zero.
    /// </para>
    /// <para>
    /// Não garante o mínimo absoluto. Achar o mínimo é NP-difícil: equivale a separar as pessoas no
    /// maior número possível de subgrupos cujos saldos somam zero. Em alguns casos o guloso usa um
    /// pagamento a mais (veja os testes). Empates de valor são decididos pela ordem de Id, para as
    /// sugestões não mudarem entre uma consulta e outra.
    /// </para>
    /// </remarks>
    /// <example>A deve 30 a B e B deve 30 a C: B fica quite, e a sugestão é A pagar 30 a C.</example>
    public static IReadOnlyList<Pagamento> Simplificar(IReadOnlyDictionary<Guid, long> saldos)
    {
        var soma = saldos.Values.Sum();
        if (soma != 0)
        {
            throw new ArgumentException($"Os saldos somam {soma} centavos, e não zero.", nameof(saldos));
        }

        // Quanto cada um ainda deve ou tem a receber, sempre positivo.
        var devedores = saldos.Where(s => s.Value < 0).ToDictionary(s => s.Key, s => -s.Value);
        var credores = saldos.Where(s => s.Value > 0).ToDictionary(s => s.Key, s => s.Value);

        var pagamentos = new List<Pagamento>();

        // Como os saldos somam zero, devedores e credores acabam juntos.
        while (devedores.Count > 0)
        {
            var (devedor, deve) = Maior(devedores);
            var (credor, aReceber) = Maior(credores);
            var valor = Math.Min(deve, aReceber);

            pagamentos.Add(new Pagamento(devedor, credor, valor));
            Abater(devedores, devedor, valor);
            Abater(credores, credor, valor);
        }

        return pagamentos;
    }

    private static KeyValuePair<Guid, long> Maior(Dictionary<Guid, long> valores) =>
        valores.OrderByDescending(v => v.Value).ThenBy(v => v.Key).First();

    private static void Abater(Dictionary<Guid, long> valores, Guid pessoa, long valor)
    {
        valores[pessoa] -= valor;

        if (valores[pessoa] == 0)
        {
            valores.Remove(pessoa);
        }
    }
}
