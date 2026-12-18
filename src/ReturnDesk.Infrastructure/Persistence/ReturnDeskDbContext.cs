using Microsoft.EntityFrameworkCore;
using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Infrastructure.Persistence;

public sealed class ReturnDeskDbContext : DbContext
{
    public ReturnDeskDbContext(DbContextOptions<ReturnDeskDbContext> options)
        : base(options)
    {
    }

    public DbSet<OrderRecord> Orders => Set<OrderRecord>();
    public DbSet<OrderItemRecord> OrderItems => Set<OrderItemRecord>();
    public DbSet<ReturnCaseRecord> ReturnCases => Set<ReturnCaseRecord>();
    public DbSet<DecisionRecord> Decisions => Set<DecisionRecord>();
    public DbSet<CasePhotoRecord> CasePhotos => Set<CasePhotoRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<OrderRecord>(entity =>
        {
            entity.ToTable("Orders");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.CustomerName).HasMaxLength(200).IsRequired();
            entity.HasMany(x => x.Items)
                  .WithOne()
                  .HasForeignKey(x => x.OrderId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<OrderItemRecord>(entity =>
        {
            entity.ToTable("OrderItems");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.ProductName).HasMaxLength(200).IsRequired();
            entity.Property(x => x.PricePaid).HasPrecision(18, 2);
            entity.HasMany(x => x.Cases)
                  .WithOne()
                  .HasForeignKey(x => x.OrderItemId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ReturnCaseRecord>(entity =>
        {
            entity.ToTable("ReturnCases");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.PolicyName).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Description).HasMaxLength(2000).IsRequired();
            entity.Property(x => x.Type).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(32);
            entity.Property(x => x.Resolution).HasConversion<string>().HasMaxLength(32);

            entity.HasMany(x => x.Decisions)
                  .WithOne()
                  .HasForeignKey(x => x.ReturnCaseId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(x => x.Photos)
                  .WithOne()
                  .HasForeignKey(x => x.ReturnCaseId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DecisionRecord>(entity =>
        {
            entity.ToTable("Decisions");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Employee).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Reason).HasMaxLength(2000).IsRequired();
            entity.Property(x => x.Evidence).HasMaxLength(1000);
            entity.Property(x => x.NewStatus).HasConversion<string>().HasMaxLength(32);
        });

        modelBuilder.Entity<CasePhotoRecord>(entity =>
        {
            entity.ToTable("CasePhotos");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.Path).HasMaxLength(1000).IsRequired();
        });
    }
}

public sealed class OrderRecord
{
    public Guid Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public DateTime PurchasedAt { get; set; }
    public List<OrderItemRecord> Items { get; set; } = new();
}

public sealed class OrderItemRecord
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal PricePaid { get; set; }
    public List<ReturnCaseRecord> Cases { get; set; } = new();
}

public sealed class ReturnCaseRecord
{
    public Guid Id { get; set; }
    public Guid OrderItemId { get; set; }
    public CaseType Type { get; set; }
    public string PolicyName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public CaseStatus Status { get; set; }
    public Resolution? Resolution { get; set; }
    public List<DecisionRecord> Decisions { get; set; } = new();
    public List<CasePhotoRecord> Photos { get; set; } = new();
}

public sealed class DecisionRecord
{
    public Guid Id { get; set; }
    public Guid ReturnCaseId { get; set; }
    public CaseStatus NewStatus { get; set; }
    public string Employee { get; set; } = string.Empty;
    public string Reason { get; set; } = string.Empty;
    public DateTime DecidedAt { get; set; }
    public string? Evidence { get; set; }
}

public sealed class CasePhotoRecord
{
    public Guid Id { get; set; }
    public Guid ReturnCaseId { get; set; }
    public string Path { get; set; } = string.Empty;
}