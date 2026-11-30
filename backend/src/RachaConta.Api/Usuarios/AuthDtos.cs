namespace RachaConta.Api.Usuarios;

public record RegistrarRequest(string? Nome, string? Email, string? Senha);

public record UsuarioResponse(Guid Id, string Nome, string Email, bool EhVisitante)
{
    public static UsuarioResponse De(User usuario) => new(usuario.Id, usuario.Nome, usuario.Email, usuario.EhVisitante);
}

public record LoginRequest(string? Email, string? Senha);

public record LoginResponse(string Token, DateTimeOffset ExpiraEm, UsuarioResponse Usuario);
