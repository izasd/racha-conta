using RachaConta.Api.Despesas;
using RachaConta.Api.Pagamentos;

namespace RachaConta.Tests.Pagamentos;

public class ValidadorDePagamentoTests
{
    private static readonly Guid Ana = Guid.NewGuid();
    private static readonly Guid Bruno = Guid.NewGuid();
    private static readonly Guid DeFora = Guid.NewGuid();

    private static readonly HashSet<Guid> Membros = [Ana, Bruno];

    private static readonly RegistrarPagamentoRequest Valido = new(Bruno, Ana, 3_000, new DateOnly(2026, 11, 30));

    [Fact]
    public void RequisicaoValida_DevolveOsDados()
    {
        Assert.True(ValidadorDePagamento.TentarValidar(Valido, Membros, out var pagamento, out var erros));

        Assert.Empty(erros);
        Assert.Equal(new PagamentoValido(Bruno, Ana, 3_000, new DateOnly(2026, 11, 30)), pagamento);
    }

    [Fact]
    public void TudoVazio_DevolveOErroDeCadaCampo()
    {
        var requisicao = new RegistrarPagamentoRequest(null, null, null, null);

        Assert.False(ValidadorDePagamento.TentarValidar(requisicao, Membros, out var pagamento, out var erros));

        Assert.Null(pagamento);
        Assert.Equal(["data", "deId", "paraId", "valorCentavos"], erros.Keys.Order());
    }

    [Fact]
    public void QuemPagouNaoEhMembro_Recusa()
    {
        AssertSoErroEm("deId", Valido with { DeId = DeFora });
    }

    [Fact]
    public void QuemRecebeuNaoEhMembro_Recusa()
    {
        AssertSoErroEm("paraId", Valido with { ParaId = DeFora });
    }

    [Fact]
    public void PagamentoParaSiMesmo_Recusa()
    {
        var erros = AssertSoErroEm("paraId", Valido with { ParaId = Bruno });

        Assert.Equal(["Quem recebe precisa ser outra pessoa, e não quem pagou."], erros["paraId"]);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-100)]
    [InlineData(Expense.ValorMaximoCentavos + 1)]
    public void ValorForaDosLimites_Recusa(long valor)
    {
        AssertSoErroEm("valorCentavos", Valido with { ValorCentavos = valor });
    }

    [Fact]
    public void SemData_Recusa()
    {
        AssertSoErroEm("data", Valido with { Data = null });
    }

    private static Dictionary<string, string[]> AssertSoErroEm(string campo, RegistrarPagamentoRequest requisicao)
    {
        Assert.False(ValidadorDePagamento.TentarValidar(requisicao, Membros, out _, out var erros));
        Assert.Equal([campo], erros.Keys);
        return erros;
    }
}
