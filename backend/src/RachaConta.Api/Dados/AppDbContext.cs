using Microsoft.EntityFrameworkCore;
using RachaConta.Api.Despesas;
using RachaConta.Api.Grupos;
using RachaConta.Api.Pagamentos;
using RachaConta.Api.Usuarios;
using RachaConta.Domain;

namespace RachaConta.Api.Dados;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Group> Groups => Set<Group>();
    public DbSet<GroupMember> GroupMembers => Set<GroupMember>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<ExpenseShare> ExpenseShares => Set<ExpenseShare>();
    public DbSet<Settlement> Settlements => Set<Settlement>();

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

        modelBuilder.Entity<Expense>(despesa =>
        {
            // Última barreira contra valores impossíveis, caso a validação da API falhe.
            despesa.ToTable(t => t.HasCheckConstraint("CK_Expenses_ValorCentavos", "\"ValorCentavos\" > 0"));

            despesa.Property(d => d.Descricao).HasMaxLength(Expense.TamanhoMaximoDescricao);

            // Texto ("Igual") em vez de número: o banco fica legível e a ordem do enum pode mudar.
            despesa.Property(d => d.TipoDivisao).HasConversion<string>().HasMaxLength(20);

            // As despesas são sempre lidas por grupo, da mais recente para a mais antiga.
            despesa.HasIndex(d => new { d.GroupId, d.Data });

            // Apagar um grupo apaga as despesas dele.
            despesa.HasOne<Group>()
                .WithMany()
                .HasForeignKey(d => d.GroupId)
                .OnDelete(DeleteBehavior.Cascade);

            despesa.HasOne<User>()
                .WithMany()
                .HasForeignKey(d => d.PagoPorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ExpenseShare>(parte =>
        {
            parte.ToTable(t =>
            {
                // Zero é possível: 2 centavos divididos entre 3 pessoas dão 1 + 1 + 0.
                t.HasCheckConstraint("CK_ExpenseShares_ValorCentavos", "\"ValorCentavos\" >= 0");
                t.HasCheckConstraint(
                    "CK_ExpenseShares_PontosBase",
                    $"\"PontosBase\" IS NULL OR \"PontosBase\" BETWEEN 1 AND {Divisao.CemPorCento}");
            });

            parte.HasKey(p => new { p.ExpenseId, p.UserId });

            // Apagar uma despesa apaga as partes dela.
            parte.HasOne<Expense>()
                .WithMany(d => d.Partes)
                .HasForeignKey(p => p.ExpenseId)
                .OnDelete(DeleteBehavior.Cascade);

            parte.HasOne<User>()
                .WithMany()
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Settlement>(pagamento =>
        {
            pagamento.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Settlements_ValorCentavos", "\"ValorCentavos\" > 0");
                t.HasCheckConstraint("CK_Settlements_DeParaDiferentes", "\"DeUserId\" <> \"ParaUserId\"");
            });

            // Os pagamentos são sempre lidos por grupo (saldos e histórico).
            pagamento.HasIndex(p => new { p.GroupId, p.Data });

            // Apagar um grupo apaga os pagamentos dele.
            pagamento.HasOne<Group>()
                .WithMany()
                .HasForeignKey(p => p.GroupId)
                .OnDelete(DeleteBehavior.Cascade);

            pagamento.HasOne<User>()
                .WithMany()
                .HasForeignKey(p => p.DeUserId)
                .OnDelete(DeleteBehavior.Restrict);

            pagamento.HasOne<User>()
                .WithMany()
                .HasForeignKey(p => p.ParaUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
