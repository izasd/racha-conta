using RachaConta.Api.Despesas;

namespace RachaConta.Tests.Despesas;

public class ValidadorDeDespesaTests
{
    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly Guid Bruno = Guid.NewGuid();
    private static readonly Guid Caio = Guid.NewGuid();
    private static readonly Guid DeFora = Guid.NewGuid();

    private static readonly HashSet<Guid> Membros = [Ana, Bruno, Caio];

    private static readonly SalvarDespesaRequest Valida =
        new("  Jantar  ", 10_000, Ana, new DateOnly(2026, 11, 27), [Ana, Bruno, Caio]);

    [Fact]
    public void TentarValidar_RequisicaoValida_DevolveOsDadosComADescricaoAparada()
    {
        Assert.True(ValidadorDeDespesa.TentarValidar(Valida, Membros, out var despesa, out var erros));

        Assert.Empty(erros);
        Assert.Equal("Jantar", despesa.Descricao);
        Assert.Equal(10_000, despesa.ValorCentavos);
        Assert.Equal(Ana, despesa.PagoPorId);
        Assert.Equal(new DateOnly(2026, 11, 27), despesa.Data);
        Assert.Equal([Ana, Bruno, Caio], despesa.Participantes);
    }

    [Fact]
    public void TentarValidar_QuemPagouNaoParticipa_EhValido()
    {
        // Pagar por outras pessoas é comum: quem paga não precisa estar na divisão.
        var requisicao = Valida with { Participantes = [Bruno, Caio] };

        Assert.True(ValidadorDeDespesa.TentarValidar(requisicao, Membros, out _, out _));
    }

    [Fact]
    public void TentarValidar_ParticipanteRepetido_EntraUmaVezSo()
    {
        var requisicao = Valida with { Participantes = [Ana, Bruno, Ana] };

        Assert.True(ValidadorDeDespesa.TentarValidar(requisicao, Membros, out var despesa, out _));
        Assert.Equal([Ana, Bruno], despesa.Participantes);
    }

    [Fact]
    public void TentarValidar_TudoVazio_DevolveOErroDeCadaCampo()
    {
        var requisicao = new SalvarDespesaRequest(null, null, null, null, null);

        Assert.False(ValidadorDeDespesa.TentarValidar(requisicao, Membros, out var despesa, out var erros));

        Assert.Null(despesa);
        Assert.Equal(["data", "descricao", "pagoPorId", "participantes", "valorCentavos"], erros.Keys.Order());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void TentarValidar_DescricaoEmBranco_Recusa(string descricao)
    {
        AssertErroEm("descricao", Valida with { Descricao = descricao });
    }

    [Fact]
    public void TentarValidar_DescricaoAcimaDoTamanhoMaximo_Recusa()
    {
        AssertErroEm("descricao", Valida with { Descricao = new string('a', Expense.TamanhoMaximoDescricao + 1) });
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    [InlineData(Expense.ValorMaximoCentavos + 1)]
    public void TentarValidar_ValorForaDosLimites_Recusa(long valor)
    {
        AssertErroEm("valorCentavos", Valida with { ValorCentavos = valor });
    }

    [Theory]
    [InlineData(1)]
    [InlineData(Expense.ValorMaximoCentavos)]
    public void TentarValidar_ValorNosLimites_Aceita(long valor)
    {
        Assert.True(ValidadorDeDespesa.TentarValidar(Valida with { ValorCentavos = valor }, Membros, out _, out _));
    }

    [Fact]
    public void TentarValidar_QuemPagouNaoEhMembro_Recusa()
    {
        AssertErroEm("pagoPorId", Valida with { PagoPorId = DeFora });
    }

    [Fact]
    public void TentarValidar_SemParticipantes_Recusa()
    {
        AssertErroEm("participantes", Valida with { Participantes = [] });
    }

    [Fact]
    public void TentarValidar_ParticipanteQueNaoEhMembro_Recusa()
    {
        AssertErroEm("participantes", Valida with { Participantes = [Ana, DeFora] });
    }

    private static void AssertErroEm(string campo, SalvarDespesaRequest requisicao)
    {
        Assert.False(ValidadorDeDespesa.TentarValidar(requisicao, Membros, out _, out var erros));
        Assert.Equal([campo], erros.Keys);
    }
}
