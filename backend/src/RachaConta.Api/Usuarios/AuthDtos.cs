namespace RachaConta.Api.Usuarios;

public record RegistrarRequest(string? Nome, string? Email, string? Senha);

public record UsuarioResponse(Guid Id, string Nome, string Email)
{
    public static UsuarioResponse De(User usuario) => new(usuario.Id, usuario.Nome, usuario.Email);
}
