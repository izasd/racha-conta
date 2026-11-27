namespace RachaConta.Api.Grupos;

public class Group
{
    public const int TamanhoMaximoNome = 100;
    public const int TamanhoCodigoConvite = 12;

    /// <summary>Gerado pelo Npgsql quando o grupo é adicionado ao DbContext (UUID versão 7).</summary>
    public Guid Id { get; set; }

    public required string Nome { get; set; }

    public Guid CriadoPorId { get; set; }

    /// <summary>Código aleatório do link de convite: quem tem o código pode entrar no grupo.</summary>
    public required string CodigoConvite { get; set; }

    public DateTime CriadoEm { get; set; }

    public List<GroupMember> Membros { get; set; } = [];
}
