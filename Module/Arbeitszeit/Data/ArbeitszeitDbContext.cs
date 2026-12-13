using Microsoft.EntityFrameworkCore;
using Schreibtisch.Module.Arbeitszeit.Models;

namespace Schreibtisch.Module.Arbeitszeit.Data;

public class ArbeitszeitDbContext(DbContextOptions<ArbeitszeitDbContext> options) : DbContext(options)
{
    public DbSet<Zeiteintrag> Zeiteintraege => Set<Zeiteintrag>();
    public DbSet<Ort> Orte => Set<Ort>();
    public DbSet<Abwesenheitsart> Abwesenheitsarten => Set<Abwesenheitsart>();
    public DbSet<Abwesenheit> Abwesenheiten => Set<Abwesenheit>();
    public DbSet<FreierTag> FreieTage => Set<FreierTag>();
    public DbSet<DeaktivierterFeiertag> DeaktivierteFeiertage => Set<DeaktivierterFeiertag>();
    public DbSet<Urlaubsjahr> Urlaubsjahre => Set<Urlaubsjahr>();
    public DbSet<SaldoKorrektur> SaldoKorrekturen => Set<SaldoKorrektur>();
    public DbSet<ZeitModell> ZeitEinstellungen => Set<ZeitModell>();
    public DbSet<Einstellung> Einstellungen => Set<Einstellung>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Zeiteintrag>(e =>
        {
            e.ToTable("Zeiteintraege");
            e.HasIndex(x => x.Beginn);
            e.Property(x => x.Art).HasConversion<string>().HasMaxLength(10);
            // „höchstens ein offener Eintrag“ sichert ein Ausdrucksindex, siehe ArbeitszeitModul
        });
        b.Entity<Ort>(e => e.ToTable("Orte"));
        b.Entity<Abwesenheitsart>(e =>
        {
            e.ToTable("Abwesenheitsarten");
            e.Property(x => x.Wirkung).HasConversion<string>().HasMaxLength(20);
        });
        b.Entity<Abwesenheit>(e =>
        {
            e.ToTable("Abwesenheiten");
            e.HasIndex(x => new { x.Datum, x.ArtId }).IsUnique();
        });
        b.Entity<FreierTag>(e => e.ToTable("FreieTage"));
        b.Entity<DeaktivierterFeiertag>(e => e.ToTable("DeaktivierteFeiertage"));
        b.Entity<Urlaubsjahr>(e => { e.ToTable("Urlaubsjahre"); e.HasKey(x => x.Jahr); });
        b.Entity<SaldoKorrektur>(e => e.ToTable("SaldoKorrekturen"));
        b.Entity<ZeitModell>(e => e.ToTable("ZeitEinstellungen"));
        b.Entity<Einstellung>(e => { e.ToTable("Einstellungen"); e.HasKey(x => x.Schluessel); });
    }
}
