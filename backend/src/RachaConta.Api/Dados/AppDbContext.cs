using Microsoft.EntityFrameworkCore;
using RachaConta.Api.Grupos;
using RachaConta.Api.Usuarios;

namespace RachaConta.Api.Dados;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<GroupMember> GroupMembers => Set<GroupMember>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(usuario =>
        {
            usuario.Property(u => u.Nome).HasMaxLength(User.TamanhoMaximoNome);
            usuario.Property(u => u.Email).HasMaxLength(User.TamanhoMaximoEmail);
            usuario.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Group>(grupo =>
        {
            grupo.Property(g => g.Nome).HasMaxLength(Group.TamanhoMaximoNome);
            grupo.Property(g => g.CodigoConvite).HasMaxLength(Group.TamanhoCodigoConvite);
            grupo.HasIndex(g => g.CodigoConvite).IsUnique();

            // Uma conta com grupos não pode ser apagada: os grupos (e, depois, as despesas)
            // dos outros membros sumiriam junto.
            grupo.HasOne<User>()
                .WithMany()
                .HasForeignKey(g => g.CriadoPorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<GroupMember>(membro =>
        {
            membro.HasKey(m => new { m.GroupId, m.UserId });

            // A chave começa por GroupId; este índice atende "grupos de um usuário".
            membro.HasIndex(m => m.UserId);

            // Apagar um grupo apaga as participações nele.
            membro.HasOne(m => m.Grupo)
                .WithMany(g => g.Membros)
                .HasForeignKey(m => m.GroupId)
                .OnDelete(DeleteBehavior.Cascade);

            membro.HasOne(m => m.Usuario)
                .WithMany()
                .HasForeignKey(m => m.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
