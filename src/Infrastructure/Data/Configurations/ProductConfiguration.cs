using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Domain.Entities;

namespace Infrastructure.Data.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        // Table configuration
        builder.ToTable("Product");

        // Primary key
        builder.HasKey(p => p.Id);

        // Property constraints
        builder.Property(p => p.Id)
            .UseIdentityColumn();

        builder.Property(p => p.ProductName)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(p => p.CreatedBy)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(p => p.CreatedOn)
            .IsRequired();

        builder.Property(p => p.ModifiedBy)
            .HasMaxLength(100)
            .IsRequired(false);

        builder.Property(p => p.ModifiedOn)
            .IsRequired(false);

        // One-to-many relationship with cascade delete on DB level
        builder.HasMany(p => p.Items)
            .WithOne(i => i.Product)
            .HasForeignKey(i => i.ProductId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes for performance optimization on search and sorting
        builder.HasIndex(p => p.ProductName);
        builder.HasIndex(p => p.CreatedOn);
    }
}

