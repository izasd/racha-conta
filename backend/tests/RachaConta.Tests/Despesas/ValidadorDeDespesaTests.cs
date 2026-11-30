using RachaConta.Api.Despesas;
using RachaConta.Domain;

namespace RachaConta.Tests.Despesas;

public class ValidadorDeDespesaTests
{
    // Ids em ordem conhecida (Ana < Bruno < Caio), para saber quem recebe o centavo que sobra.
    private static readonly Guid Ana = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Bruno = new("00000000-0000-0000-0000-000000000002");
    private static readonly Guid Caio = new("00000000-0000-0000-0000-000000000003");
    private static readonly Guid DeFora = new("00000000-0000-0000-0000-000000000099");

    private static readonly HashSet<Guid> Membros = [Ana, Bruno, Caio];

    private static ParticipanteRequest P(Guid id, long? valorCentavos = null, decimal? porcentagem = null) =>
        new(id, valorCentavos, porcentagem);

    private static readonly SalvarDespesaRequest Valida =
        new("  Jantar  ", 10_000, Ana, new DateOnly(2026, 11, 30), null, [P(Ana), P(Bruno), P(Caio)]);

    // Divisão igual (o padrão)

    [Fact]
    public void SemTipoDivisao_DivideEmPartesIguais()
    {
        var despesa = Validar(Valida);

        Assert.Equal("Jantar", despesa.Descricao);
        Assert.Equal(10_000, despesa.ValorCentavos);
        Assert.Equal(Ana, despesa.PagoPorId);
        Assert.Equal(new DateOnly(2026, 11, 30), despesa.Data);
        Assert.Equal(TipoDivisao.Igual, despesa.TipoDivisao);
        Assert.Equal(3_334, despesa.Partes[Ana]);
        Assert.Equal(3_333, despesa.Partes[Bruno]);
        Assert.Equal(3_333, despesa.Partes[Caio]);
        Assert.Null(despesa.PontosBase);
    }

    [Fact]
    public void QuemPagouNaoParticipa_EhValido()
    {
        // Pagar por outras pessoas é comum: quem paga não precisa estar na divisão.
        var despesa = Validar(Valida with { Participantes = [P(Bruno), P(Caio)] });

        Assert.Equal([Bruno, Caio], despesa.Partes.Keys.Order());
    }

    [Fact]
    public void DivisaoIgualComValorOuPorcentagem_Recusa()
    {
        var requisicao = Valida with { Participantes = [P(Ana, valorCentavos: 5_000), P(Bruno)] };

        AssertErro("participantes", requisicao, "Na divisão igual, não informe valorCentavos nem porcentagem dos participantes.");
    }

    // Por valor

    [Fact]
    public void PorValor_UsaOValorDeCadaUm()
    {
        var requisicao = Valida with
        {
            TipoDivisao = TipoDivisao.PorValor,
            Participantes = [P(Ana, valorCentavos: 6_000), P(Bruno, valorCentavos: 4_000)],
        };

        var despesa = Validar(requisicao);

        Assert.Equal(TipoDivisao.PorValor, despesa.TipoDivisao);
        Assert.Equal(6_000, despesa.Partes[Ana]);
        Assert.Equal(4_000, despesa.Partes[Bruno]);
        Assert.Null(despesa.PontosBase);
    }

    [Fact]
    public void PorValor_SomaDiferenteDoTotal_Recusa()
    {
        var requisicao = Valida with
        {
            TipoDivisao = TipoDivisao.PorValor,
            Participantes = [P(Ana, valorCentavos: 6_000), P(Bruno, valorCentavos: 3_000)],
        };

        AssertErro("participantes", requisicao,
            "As partes somam R$ 90,00, R$ 10,00 a menos que o total da despesa (R$ 100,00).");
    }

    [Fact]
    public void PorValor_SemOValorDeAlguem_Recusa()
    {
        var requisicao = Valida with
        {
            TipoDivisao = TipoDivisao.PorValor,
            Participantes = [P(Ana, valorCentavos: 10_000), P(Bruno)],
        };

        AssertErro("participantes", requisicao, "Na divisão por valor, informe só o valorCentavos de cada participante.");
    }

    [Fact]
    public void SomaQueNaoFecha_ApareceJuntoComOsOutrosErros()
    {
        var requisicao = Valida with
        {
            Descricao = " ",
            TipoDivisao = TipoDivisao.PorValor,
            Participantes = [P(Ana, valorCentavos: 6_000), P(Bruno, valorCentavos: 3_000)],
        };

        Assert.False(ValidadorDeDespesa.TentarValidar(requisicao, Membros, out _, out var erros));

        Assert.Equal(["descricao", "participantes"], erros.Keys.Order());
    }

    // Por porcentagem

    [Fact]
    public void PorPorcentagem_DivideEGuardaAsPorcentagens()
    {
        // 60% e 40% de R$ 100,01: 6000,6 e 4000,4. O centavo que sobra vai para a Ana, que perdeu mais.
        var requisicao = Valida with
        {
            ValorCentavos = 10_001,
            TipoDivisao = TipoDivisao.PorPorcentagem,
            Participantes = [P(Ana, porcentagem: 60), P(Bruno, porcentagem: 40)],
        };

        var despesa = Validar(requisicao);

        Assert.Equal(TipoDivisao.PorPorcentagem, despesa.TipoDivisao);
        Assert.Equal(6_001, despesa.Partes[Ana]);
        Assert.Equal(4_000, despesa.Partes[Bruno]);
        Assert.Equal(6_000, despesa.PontosBase![Ana]);
        Assert.Equal(4_000, despesa.PontosBase[Bruno]);
    }

    [Fact]
    public void PorPorcentagem_ComDuasCasasDecimais_Aceita()
    {
        var requisicao = Valida with
        {
            TipoDivisao = TipoDivisao.PorPorcentagem,
            Participantes = [P(Ana, porcentagem: 33.33m), P(Bruno, porcentagem: 33.33m), P(Caio, porcentagem: 33.34m)],
        };

        var despesa = Validar(requisicao);

        Assert.Equal(3_334, despesa.PontosBase![Caio]);
        Assert.Equal(10_000, despesa.Partes.Values.Sum());
    }

    [Theory]
    [InlineData("33.333")]
    [InlineData("0")]
    [InlineData("-10")]
    [InlineData("100.01")]
    public void PorPorcentagem_ForaDoFormato_Recusa(string porcentagem)
    {
        var requisicao = Valida with
        {
            TipoDivisao = TipoDivisao.PorPorcentagem,
            Participantes = [P(Ana, porcentagem: decimal.Parse(porcentagem, System.Globalization.CultureInfo.InvariantCulture)), P(Bruno, porcentagem: 50)],
        };

        AssertErro("participantes", requisicao,
            "Cada porcentagem precisa ser maior que 0 e no máximo 100, com até duas casas decimais (ex.: 33.33).");
    }

    [Fact]
    public void PorPorcentagem_SomaDiferenteDe100_Recusa()
    {
        var requisicao = Valida with
        {
            TipoDivisao = TipoDivisao.PorPorcentagem,
            Participantes = [P(Ana, porcentagem: 50), P(Bruno, porcentagem: 49.99m)],
        };

        AssertErro("participantes", requisicao, "As porcentagens somam 99,99%, 0,01% a menos que 100%.");
    }

    [Fact]
    public void PorPorcentagem_ComValorCentavos_Recusa()
    {
        var requisicao = Valida with
        {
            TipoDivisao = TipoDivisao.PorPorcentagem,
            Participantes = [P(Ana, valorCentavos: 5_000, porcentagem: 50), P(Bruno, porcentagem: 50)],
        };

        AssertErro("participantes", requisicao, "Na divisão por porcentagem, informe só a porcentagem de cada participante.");
    }

    [Fact]
    public void TipoDivisaoForaDoEnum_Recusa()
    {
        AssertErro("tipoDivisao", Valida with { TipoDivisao = (TipoDivisao)99 },
            "Informe a forma de divisão: igual, porValor ou porPorcentagem.");
    }

    // Participantes

    [Fact]
    public void SemParticipantes_Recusa()
    {
        AssertErro("participantes", Valida with { Participantes = [] }, "Escolha pelo menos um participante.");
    }

    [Fact]
    public void ParticipanteSemUsuarioId_Recusa()
    {
        AssertErro("participantes", Valida with { Participantes = [P(Ana), new ParticipanteRequest(null, null, null)] },
            "Informe o usuarioId de cada participante.");
    }

    [Fact]
    public void ParticipanteRepetido_Recusa()
    {
        AssertErro("participantes", Valida with { Participantes = [P(Ana), P(Bruno), P(Ana)] },
            "Cada participante pode aparecer uma vez só.");
    }

    [Fact]
    public void ParticipanteQueNaoEhMembro_Recusa()
    {
        AssertErro("participantes", Valida with { Participantes = [P(Ana), P(DeFora)] },
            "Todos os participantes precisam ser membros do grupo.");
    }

    // Outros campos

    [Fact]
    public void TudoVazio_DevolveOErroDeCadaCampo()
    {
        var requisicao = new SalvarDespesaRequest(null, null, null, null, null, null);

        Assert.False(ValidadorDeDespesa.TentarValidar(requisicao, Membros, out var despesa, out var erros));

        Assert.Null(despesa);
        Assert.Equal(["data", "descricao", "pagoPorId", "participantes", "valorCentavos"], erros.Keys.Order());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void DescricaoEmBranco_Recusa(string descricao)
    {
        AssertSoErroEm("descricao", Valida with { Descricao = descricao });
    }

    [Fact]
    public void DescricaoAcimaDoTamanhoMaximo_Recusa()
    {
        AssertSoErroEm("descricao", Valida with { Descricao = new string('a', Expense.TamanhoMaximoDescricao + 1) });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    [InlineData(Expense.ValorMaximoCentavos + 1)]
    public void ValorForaDosLimites_Recusa(long valor)
    {
        AssertSoErroEm("valorCentavos", Valida with { ValorCentavos = valor });
    }

    [Theory]
    [InlineData(1)]
    [InlineData(Expense.ValorMaximoCentavos)]
    public void ValorNosLimites_Aceita(long valor)
    {
        Assert.Equal(valor, Validar(Valida with { ValorCentavos = valor }).Partes.Values.Sum());
    }

    [Fact]
    public void QuemPagouNaoEhMembro_Recusa()
    {
        AssertSoErroEm("pagoPorId", Valida with { PagoPorId = DeFora });
    }

    private static DespesaValida Validar(SalvarDespesaRequest requisicao)
    {
        var valida = ValidadorDeDespesa.TentarValidar(requisicao, Membros, out var despesa, out var erros);

        Assert.True(valida, string.Join(" ", erros.SelectMany(e => e.Value)));
        return despesa!;
    }

    private static void AssertSoErroEm(string campo, SalvarDespesaRequest requisicao)
    {
        Assert.False(ValidadorDeDespesa.TentarValidar(requisicao, Membros, out _, out var erros));
        Assert.Equal([campo], erros.Keys);
    }

    private static void AssertErro(string campo, SalvarDespesaRequest requisicao, string mensagem)
    {
        AssertSoErroEm(campo, requisicao);

        ValidadorDeDespesa.TentarValidar(requisicao, Membros, out _, out var erros);
        Assert.Equal([mensagem], erros[campo]);
    }
}
