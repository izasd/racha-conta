using System.Diagnostics.CodeAnalysis;
using RachaConta.Domain;

namespace RachaConta.Api.Despesas;

/// <summary>
/// Dados de uma despesa já conferidos e divididos: a descrição aparada, a parte de cada
/// participante em centavos e, na divisão por porcentagem, a porcentagem de cada um em pontos-base.
/// </summary>
public record DespesaValida(
    string Descricao,
    long ValorCentavos,
    Guid PagoPorId,
    DateOnly Data,
    TipoDivisao TipoDivisao,
    IReadOnlyDictionary<Guid, long> Partes,
    IReadOnlyDictionary<Guid, int>? PontosBase);

public static class ValidadorDeDespesa
{
    /// <summary>
    /// Confere a requisição contra os membros atuais do grupo e divide o valor entre os
    /// participantes. Quando algo está errado, devolve false e os erros por campo, no formato do
    /// ValidationProblem.
    /// </summary>
    public static bool TentarValidar(
        SalvarDespesaRequest requisicao,
        IReadOnlySet<Guid> membrosDoGrupo,
        [NotNullWhen(true)] out DespesaValida? despesa,
        out Dictionary<string, string[]> erros)
    {
        despesa = null;
        erros = [];

        var descricao = requisicao.Descricao?.Trim();
        if (descricao is not { Length: > 0 and <= Expense.TamanhoMaximoDescricao })
        {
            erros["descricao"] = [$"Informe uma descrição com até {Expense.TamanhoMaximoDescricao} caracteres."];
        }

        var valorValido = requisicao.ValorCentavos is > 0 and <= Expense.ValorMaximoCentavos;
        if (!valorValido)
        {
            erros["valorCentavos"] = ["Informe um valor em centavos, de 1 (R$ 0,01) a 1000000000 (R$ 10.000.000,00)."];
        }

        if (requisicao.PagoPorId is not Guid pagoPorId || !membrosDoGrupo.Contains(pagoPorId))
        {
            erros["pagoPorId"] = ["Informe quem pagou. A pessoa precisa ser membro do grupo."];
        }

        if (requisicao.Data is null)
        {
            erros["data"] = ["Informe a data da despesa (AAAA-MM-DD)."];
        }

        // Números fora do enum também chegam aqui, porque o JSON aceita o tipo como número.
        var tipo = requisicao.TipoDivisao ?? TipoDivisao.Igual;
        var tipoValido = Enum.IsDefined(tipo);
        if (!tipoValido)
        {
            erros["tipoDivisao"] = ["Informe a forma de divisão: igual, porValor ou porPorcentagem."];
        }

        var participantes = requisicao.Participantes ?? [];
        var errosDosParticipantes = tipoValido ? ConferirParticipantes(participantes, tipo, membrosDoGrupo) : [];

        IReadOnlyDictionary<Guid, long>? partes = null;
        IReadOnlyDictionary<Guid, int>? pontosBase = null;

        // A divisão precisa do total e dos participantes em ordem, mas não espera os outros campos:
        // assim uma soma que não fecha aparece junto com, por exemplo, uma descrição vazia.
        if (valorValido && tipoValido && errosDosParticipantes.Count == 0)
        {
            var total = requisicao.ValorCentavos!.Value;
            string? erroDaDivisao = null;

            switch (tipo)
            {
                case TipoDivisao.Igual:
                    partes = Divisao.DividirIgual(total, participantes.Select(p => p.UsuarioId!.Value).ToList());
                    break;

                case TipoDivisao.PorValor:
                    var valores = participantes.ToDictionary(p => p.UsuarioId!.Value, p => p.ValorCentavos!.Value);
                    Divisao.TentarDividirPorValor(total, valores, out partes, out erroDaDivisao);
                    break;

                case TipoDivisao.PorPorcentagem:
                    pontosBase = participantes.ToDictionary(p => p.UsuarioId!.Value, p => EmPontosBase(p.Porcentagem!.Value));
                    Divisao.TentarDividirPorPorcentagem(total, pontosBase, out partes, out erroDaDivisao);
                    break;
            }

            if (erroDaDivisao is not null)
            {
                errosDosParticipantes.Add(erroDaDivisao);
            }
        }

        if (errosDosParticipantes.Count > 0)
        {
            erros["participantes"] = [.. errosDosParticipantes];
        }

        if (erros.Count > 0)
        {
            return false;
        }

        despesa = new DespesaValida(
            descricao!, requisicao.ValorCentavos!.Value, requisicao.PagoPorId!.Value, requisicao.Data!.Value,
            tipo, partes!, pontosBase);
        return true;
    }

    /// <summary>Confere quem participa e se cada um trouxe só o campo da forma de divisão escolhida.</summary>
    private static List<string> ConferirParticipantes(
        List<ParticipanteRequest> participantes, TipoDivisao tipo, IReadOnlySet<Guid> membrosDoGrupo)
    {
        if (participantes.Count == 0)
        {
            return ["Escolha pelo menos um participante."];
        }

        // O JSON pode trazer null no lugar de um participante.
        if (participantes.Any(p => p?.UsuarioId is null))
        {
            return ["Informe o usuarioId de cada participante."];
        }

        var erros = new List<string>();
        var ids = participantes.Select(p => p.UsuarioId!.Value).ToList();

        if (ids.Distinct().Count() != ids.Count)
        {
            erros.Add("Cada participante pode aparecer uma vez só.");
        }

        if (!ids.All(membrosDoGrupo.Contains))
        {
            erros.Add("Todos os participantes precisam ser membros do grupo.");
        }

        // Um campo da forma de divisão errada é recusado, em vez de ignorado: quem manda valores
        // e esquece o tipoDivisao recebe um erro, e não uma divisão igual que não pediu.
        var erroDoTipo = tipo switch
        {
            TipoDivisao.Igual when participantes.Any(p => p.ValorCentavos is not null || p.Porcentagem is not null) =>
                "Na divisão igual, não informe valorCentavos nem porcentagem dos participantes.",
            TipoDivisao.PorValor when participantes.Any(p => p.ValorCentavos is null || p.Porcentagem is not null) =>
                "Na divisão por valor, informe só o valorCentavos de cada participante.",
            TipoDivisao.PorPorcentagem when participantes.Any(p => p.Porcentagem is null || p.ValorCentavos is not null) =>
                "Na divisão por porcentagem, informe só a porcentagem de cada participante.",
            TipoDivisao.PorPorcentagem when !participantes.All(p => PorcentagemValida(p.Porcentagem!.Value)) =>
                "Cada porcentagem precisa ser maior que 0 e no máximo 100, com até duas casas decimais (ex.: 33.33).",
            _ => null,
        };

        if (erroDoTipo is not null)
        {
            erros.Add(erroDoTipo);
        }

        return erros;
    }

    private static bool PorcentagemValida(decimal porcentagem) =>
        porcentagem is > 0 and <= 100 && decimal.Round(porcentagem, 2) == porcentagem;

    // 33.33% são 3333 pontos-base. A porcentagem já foi conferida: tem no máximo duas casas.
    private static int EmPontosBase(decimal porcentagem) => (int)(porcentagem * 100);
}
