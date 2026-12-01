using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ISB_16_Proyecto2.Models;
namespace ISB_16_Proyecto2.Data
{
    public class PagoDigitalContext : IdentityDbContext<Usuario>
    {
        public PagoDigitalContext(DbContextOptions<PagoDigitalContext> options): base(options)
        {
        }

        public DbSet<Cuenta> Cuentas { get; set; }
        public DbSet<Recarga> Recargas { get; set; }
        public DbSet<Cobro> Cobros { get; set; }
        public DbSet<Pago> Pagos { get; set; }
        public DbSet<Movimiento> Movimientos { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder); // Obligatorio para configurar tablas de Identity

            // Relación 1:1 Usuario - Cuenta
            builder.Entity<Cuenta>()
                .HasIndex(c => c.UsuarioId)
                .IsUnique();

            // Garantiza a nivel de BD que un cobro solo tenga un pago (RF-14)
            builder.Entity<Pago>()
                .HasIndex(p => p.CobroId)
                .IsUnique();

            // Evitar borrados en cascada en registros financieros
            builder.Entity<Cobro>()
                .HasOne(c => c.Conductor)
                .WithMany(u => u.CobrosCreados)
                .HasForeignKey(c => c.ConductorId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Pago>()
                .HasOne(p => p.Cliente)
                .WithMany(u => u.PagosRealizados)
                .HasForeignKey(p => p.ClienteId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}

