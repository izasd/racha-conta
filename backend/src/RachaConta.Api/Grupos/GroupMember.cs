using RachaConta.Api.Usuarios;

namespace RachaConta.Api.Grupos;

/// <summary>Participação de um usuário num grupo. A chave é o par (GroupId, UserId).</summary>
public class GroupMember
{
    public Guid GroupId { get; set; }

    public Guid UserId { get; set; }

    public DateTime EntrouEm { get; set; }

    public Group Grupo { get; set; } = null!;

    public User Usuario { get; set; } = null!;
}
