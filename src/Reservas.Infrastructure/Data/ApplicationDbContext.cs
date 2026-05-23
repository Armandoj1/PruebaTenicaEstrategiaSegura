using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Reservas.Domain.Auth;
using Reservas.Domain.Entities;

namespace Reservas.Infrastructure.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Sitio> Sitios => Set<Sitio>();
    public DbSet<Temporada> Temporadas => Set<Temporada>();
    public DbSet<TipoAlojamiento> TiposAlojamiento => Set<TipoAlojamiento>();
    public DbSet<Habitacion> Habitaciones => Set<Habitacion>();
    public DbSet<Tarifa> Tarifas => Set<Tarifa>();
    public DbSet<Reserva> Reservas => Set<Reserva>();
    public DbSet<ReservaHabitacion> ReservaHabitaciones => Set<ReservaHabitacion>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Sitio>().HasKey(x => x.SitioId);
        builder.Entity<Temporada>().HasKey(x => x.TemporadaId);
        builder.Entity<TipoAlojamiento>().HasKey(x => x.TipoAlojamientoId);
        builder.Entity<Habitacion>().HasKey(x => x.HabitacionId);
        builder.Entity<Tarifa>().HasKey(x => x.TarifaId);
        builder.Entity<Reserva>().HasKey(x => x.ReservaId);
        builder.Entity<ReservaHabitacion>().HasKey(x => x.ReservaHabitacionId);

        builder.Entity<Sitio>().ToTable("Sitios", t => t.ExcludeFromMigrations());
        builder.Entity<Temporada>().ToTable("Temporadas", t => t.ExcludeFromMigrations());
        builder.Entity<TipoAlojamiento>().ToTable("TiposAlojamiento", t => t.ExcludeFromMigrations());
        builder.Entity<Habitacion>().ToTable("Habitaciones", t => t.ExcludeFromMigrations());
        builder.Entity<Tarifa>().ToTable("Tarifas", t => t.ExcludeFromMigrations());
        builder.Entity<Reserva>().ToTable("Reservas", t => t.ExcludeFromMigrations());
        builder.Entity<ReservaHabitacion>().ToTable("ReservaHabitaciones", t => t.ExcludeFromMigrations());

        builder.Entity<Habitacion>().HasIndex(x => x.Codigo).IsUnique();
        builder.Entity<Habitacion>().HasOne<Sitio>().WithMany().HasForeignKey(x => x.SitioId);
        builder.Entity<Habitacion>().HasOne<TipoAlojamiento>().WithMany().HasForeignKey(x => x.TipoAlojamientoId);

        builder.Entity<Tarifa>().HasOne<Sitio>().WithMany().HasForeignKey(x => x.SitioId);
        builder.Entity<Tarifa>().HasOne<Temporada>().WithMany().HasForeignKey(x => x.TemporadaId);
        builder.Entity<Tarifa>().HasOne<TipoAlojamiento>().WithMany().HasForeignKey(x => x.TipoAlojamientoId);

        builder.Entity<Temporada>().Property(x => x.Multiplicador).HasColumnType("decimal(10,2)");
        builder.Entity<Tarifa>().Property(x => x.ValorNoche).HasColumnType("decimal(18,2)");
        builder.Entity<Reserva>().Property(x => x.ValorTotal).HasColumnType("decimal(18,2)");
        builder.Entity<ReservaHabitacion>().Property(x => x.ValorNoche).HasColumnType("decimal(18,2)");

        builder.Entity<Reserva>().HasOne<Sitio>().WithMany().HasForeignKey(x => x.SitioId);
        builder.Entity<ReservaHabitacion>().HasOne<Reserva>().WithMany().HasForeignKey(x => x.ReservaId);
        builder.Entity<ReservaHabitacion>().HasOne<Habitacion>().WithMany().HasForeignKey(x => x.HabitacionId);
    }
}
