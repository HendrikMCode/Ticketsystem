using Microsoft.EntityFrameworkCore;
using Schreibtisch.Module.Snippets.Models;

namespace Schreibtisch.Module.Snippets.Data;

public class SnippetsDbContext(DbContextOptions<SnippetsDbContext> options) : DbContext(options)
{
    public DbSet<Snippet> Snippets => Set<Snippet>();
    public DbSet<Sammlung> Sammlungen => Set<Sammlung>();
    public DbSet<Tag> Tags => Set<Tag>();
    public DbSet<SnippetTag> SnippetTags => Set<SnippetTag>();
    public DbSet<Sprache> Sprachen => Set<Sprache>();
    public DbSet<Einstellung> Einstellungen => Set<Einstellung>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Snippet>(e =>
        {
            e.ToTable("Snippets");
            e.HasIndex(x => x.Kennung).IsUnique();
            e.HasIndex(x => x.SammlungId);
            e.HasIndex(x => x.Favorit);
            e.HasIndex(x => x.ZuletztBenutzt);
        });
        b.Entity<Sammlung>(e => e.ToTable("Sammlungen"));
        b.Entity<Tag>(e =>
        {
            e.ToTable("Tags");
            e.Property(x => x.Name).UseCollation("NOCASE");
            e.HasIndex(x => x.Name).IsUnique();
        });
        b.Entity<SnippetTag>(e => { e.ToTable("SnippetTags"); e.HasKey(x => new { x.SnippetId, x.TagId }); });
        b.Entity<Sprache>(e => e.ToTable("Sprachen"));
        b.Entity<Einstellung>(e => { e.ToTable("Einstellungen"); e.HasKey(x => x.Schluessel); });
    }
}
