using Microsoft.EntityFrameworkCore;
using posapp.Models;

namespace posapp.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) {}

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Sale> Sales => Set<Sale>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Batch> Batches => Set<Batch>();
    public DbSet<BatchItem> BatchItems => Set<BatchItem>();


    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Product>()
            .HasIndex(p => p.Barcode)
            .IsUnique();

        b.Entity<Sale>()
            .HasOne(s => s.Product)
            .WithMany()
            .HasForeignKey(s => s.ProductId);

        b.Entity<User>()
            .HasIndex(u => u.Username)
            .IsUnique();

        b.Entity<Batch>()
            .HasIndex(x => x.BatchCode)
            .IsUnique();

        b.Entity<BatchItem>()
            .HasOne(i => i.Batch)
            .WithMany(bat => bat.Items)
            .HasForeignKey(i => i.BatchId)
            .OnDelete(DeleteBehavior.Cascade);

        b.Entity<BatchItem>()
            .HasOne(i => i.Product)
            .WithMany()
            .HasForeignKey(i => i.ProductId);

        // Enum as string (optional, but nice in SQLite)
        b.Entity<Batch>()
            .Property(x => x.Status)
            .HasConversion<string>();

        b.Entity<Batch>()
            .Property(x => x.PaymentMethod)
            .HasConversion<string>();

        // Add relationship for Batch.ProductId
        b.Entity<Batch>()
            .HasOne(x => x.Product)
            .WithMany()
            .HasForeignKey(x => x.ProductId)
            .IsRequired(false); // Allow null since it's optional

        b.Entity<BatchItem>()
                .HasOne(i => i.Batch)
                .WithMany(bat => bat.Items)
                .HasForeignKey(i => i.BatchId)
                .OnDelete(DeleteBehavior.Cascade);

        b.Entity<BatchItem>()
            .HasOne(i => i.Product)
            .WithMany()
            .HasForeignKey(i => i.ProductId);
    }

    public override Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        // auto-update timestamps
        var entries = ChangeTracker.Entries<Product>();
        foreach (var e in entries)
        {
            if (e.State == EntityState.Modified) e.Entity.UpdatedAt = DateTime.UtcNow;
        }
        return base.SaveChangesAsync(ct);
    }
}
