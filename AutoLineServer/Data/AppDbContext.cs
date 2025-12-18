using AutoLineSharedLibrary.Models;
using Microsoft.EntityFrameworkCore;

namespace AutoLineServer.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        // DbSets
        public DbSet<Product> Products { get; set; } = default!;
        public DbSet<Category> Categories { get; set; } = default!;
        public DbSet<User> Users { get; set; } = default!;
        public DbSet<Order> Orders { get; set; } = default!;
        public DbSet<Payment> Payments { get; set; } = default!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure Product entity
            modelBuilder.Entity<Product>(entity =>
            {
                // DateUploaded is optional
                entity.Property(p => p.DateUploaded)
                    .IsRequired(false);

                // Set default value for Available
                entity.Property(p => p.Available)
                    .HasDefaultValue(true);

                // Quantity with default value 0
                entity.Property(p => p.Quantity)
                    .HasDefaultValue(0);

                // Decimal precision for Price
                entity.Property(p => p.Price)
                    .HasColumnType("decimal(18,2)");
            });

            // Configure Category entity
            modelBuilder.Entity<Category>(entity =>
            {
                // DateUploaded is optional
                entity.Property(c => c.DateUploaded)
                    .IsRequired(false);
            });

            // Configure User entity
            modelBuilder.Entity<User>(entity =>
            {
                // Email is unique and required
                entity.HasIndex(u => u.Email)
                    .IsUnique();

                entity.Property(u => u.Email)
                    .IsRequired();

                entity.Property(u => u.PasswordHash)
                    .IsRequired();

                entity.Property(u => u.DateCreated)
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.Property(u => u.IsActive)
                    .HasDefaultValue(true);

                entity.Property(u => u.Role)
                    .HasDefaultValue("User");
            });

            // Configure Order entity
            modelBuilder.Entity<Order>(entity =>
            {
                // Status stored as string in database
                entity.Property(o => o.Status)
                    .IsRequired()
                    .HasColumnType("nvarchar(20)");

                // Timestamps
                entity.Property(o => o.DateCreated)
                    .IsRequired()
                    .HasDefaultValueSql("GETUTCDATE()");

                entity.Property(o => o.DateUpdated)
                    .IsRequired(false);

                // Foreign keys
                entity.HasOne(o => o.Product)
                    .WithMany()
                    .HasForeignKey(o => o.ProductId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(o => o.User)
                    .WithMany()
                    .HasForeignKey(o => o.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Optional one-to-one with Payment
                entity.HasOne(o => o.Payment)
                    .WithOne(p => p.Order)
                    .HasForeignKey<Payment>(p => p.OrderId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Configure Payment entity
            modelBuilder.Entity<Payment>(b =>
            {
                b.HasKey(p => p.Id);
                b.Property(p => p.Amount).HasColumnType("decimal(18,2)").IsRequired();
                b.Property(p => p.CreatedAt).IsRequired();
                b.HasIndex(p => p.OrderId).IsUnique(); // one payment per order
                b.HasOne(p => p.Order)
                    .WithOne(o => o.Payment)
                    .HasForeignKey<Payment>(p => p.OrderId)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
