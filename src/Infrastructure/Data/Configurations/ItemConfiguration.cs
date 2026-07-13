using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Domain.Entities;

namespace Infrastructure.Data.Configurations;

public class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> builder)
    {
        // Table configuration
        builder.ToTable("Item");

        // Primary key
        builder.HasKey(i => i.Id);

        // Property constraints
        builder.Property(i => i.Id)
            .UseIdentityColumn();

        builder.Property(i => i.Quantity)
            .IsRequired();

        // Foreign Key is managed in the Product configuration but let's register the relationship clearly here too
        builder.HasOne(i => i.Product)
            .WithMany(p => p.Items)
            .HasForeignKey(i => i.ProductId)
            .IsRequired();

        // Explicit index on the ProductId foreign key to optimize joins
        builder.HasIndex(i => i.ProductId);
    }
}

