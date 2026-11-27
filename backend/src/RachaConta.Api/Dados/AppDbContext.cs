using Microsoft.EntityFrameworkCore;
using RachaConta.Api.Usuarios;

namespace RachaConta.Api.Dados;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(usuario =>
        {
            usuario.Property(u => u.Nome).HasMaxLength(User.TamanhoMaximoNome);
            usuario.Property(u => u.Email).HasMaxLength(User.TamanhoMaximoEmail);
            usuario.HasIndex(u => u.Email).IsUnique();
        });
    }
}
