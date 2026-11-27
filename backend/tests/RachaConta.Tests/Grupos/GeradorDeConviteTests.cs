using RachaConta.Api.Grupos;

namespace RachaConta.Tests.Grupos;

public class GeradorDeConviteTests
{
    [Fact]
    public void Gerar_TemOTamanhoDaColunaNoBanco()
    {
        Assert.Equal(Group.TamanhoCodigoConvite, GeradorDeConvite.Gerar().Length);
    }

    [Fact]
    public void Gerar_UsaApenasLetrasENumeros()
    {
        // Só caracteres que vão no caminho da URL do convite sem precisar de escape.
        for (var i = 0; i < 1_000; i++)
        {
            Assert.Matches("^[A-Za-z0-9]+$", GeradorDeConvite.Gerar());
        }
    }

    [Fact]
    public void Gerar_NaoRepeteCodigos()
    {
        var codigos = Enumerable.Range(0, 10_000).Select(_ => GeradorDeConvite.Gerar()).ToHashSet();

        Assert.Equal(10_000, codigos.Count);
    }
}
