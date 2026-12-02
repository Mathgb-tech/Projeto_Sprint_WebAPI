using Microsoft.EntityFrameworkCore;
using Sprint3.Models;

namespace Sprint3.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<Cliente> Clientes { get; set; }
        public DbSet<Conta> Contas { get; set; }
        public DbSet<Transacao> Transacoes { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Impedir CPF e Email duplicados
            modelBuilder.Entity<Cliente>()
                .HasIndex(c => c.CPF)
                .IsUnique();

            modelBuilder.Entity<Cliente>()
                .HasIndex(c => c.Email)
                .IsUnique();

            // Armazenar Enums como texto
            modelBuilder.Entity<Conta>()
                .Property(c => c.Tipo)
                .HasConversion<string>();

            modelBuilder.Entity<Conta>()
                .Property(c => c.Status)
                .HasConversion<string>();

            modelBuilder.Entity<Transacao>()
                .Property(t => t.Tipo)
                .HasConversion<string>();

            // Preservar os relacionamentos
            modelBuilder.Entity<Conta>()
                .HasOne(c => c.Cliente)
                .WithMany(c => c.Contas)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Transacao>()
                .HasOne(t => t.Conta)
                .WithMany(c => c.Transacoes)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
