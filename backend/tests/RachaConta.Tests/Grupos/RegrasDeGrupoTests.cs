using RachaConta.Api.Grupos;

namespace RachaConta.Tests.Grupos;

public class RegrasDeGrupoTests
{
    [Theory]
    [InlineData("Viagem para Floripa", "Viagem para Floripa")]
    [InlineData("  Apartamento 302  ", "Apartamento 302")]
    public void NormalizarNome_NomeValido_RetornaAparado(string nome, string esperado)
    {
        Assert.Equal(esperado, RegrasDeGrupo.NormalizarNome(nome));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NormalizarNome_NomeVazio_RetornaNulo(string? nome)
    {
        Assert.Null(RegrasDeGrupo.NormalizarNome(nome));
    }

    [Fact]
    public void NormalizarNome_NoTamanhoMaximo_Aceita()
    {
        var nome = new string('a', Group.TamanhoMaximoNome);

        Assert.Equal(nome, RegrasDeGrupo.NormalizarNome(nome));
    }

    [Fact]
    public void NormalizarNome_AcimaDoTamanhoMaximo_RetornaNulo()
    {
        Assert.Null(RegrasDeGrupo.NormalizarNome(new string('a', Group.TamanhoMaximoNome + 1)));
    }
}
