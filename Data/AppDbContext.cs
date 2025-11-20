using ApiRepositorioLibros.Models;
using Microsoft.EntityFrameworkCore;

namespace ApiRepositorioLibros.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        // Aquí definimos las tablas que EF Core debe gestionar
        public DbSet<Usuario> Usuarios { get; set; }
        public DbSet<Libro> Libros { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configuraciones extra si las necesitaras en el futuro
            // Por ejemplo, asegurar que el email sea único a nivel de base de datos
            modelBuilder.Entity<Usuario>()
                .HasIndex(u => u.Email)
                .IsUnique();
        }
    }
}