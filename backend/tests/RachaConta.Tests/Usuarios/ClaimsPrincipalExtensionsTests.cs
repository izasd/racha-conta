using System.Security.Claims;
using RachaConta.Api.Usuarios;

namespace RachaConta.Tests.Usuarios;

public class ClaimsPrincipalExtensionsTests
{
    [Fact]
    public void ObterIdDoUsuario_ComClaimSub_RetornaOId()
    {
        var id = Guid.NewGuid();
        var usuario = new ClaimsPrincipal(new ClaimsIdentity([new Claim("sub", id.ToString())], "Bearer"));

        Assert.Equal(id, usuario.ObterIdDoUsuario());
    }

    [Fact]
    public void ObterIdDoUsuario_SemClaimSub_LancaExcecao()
    {
        var usuario = new ClaimsPrincipal(new ClaimsIdentity([new Claim("email", "ana@exemplo.com")], "Bearer"));

        Assert.Throws<InvalidOperationException>(() => usuario.ObterIdDoUsuario());
    }
}
