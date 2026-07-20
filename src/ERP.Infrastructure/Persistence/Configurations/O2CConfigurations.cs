using ERP.Domain.Entities.O2C;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations;

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("Customers");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).HasColumnName("CustomerId");
        builder.Property(c => c.CustomerCode).HasMaxLength(20).IsRequired();
        builder.HasIndex(c => c.CustomerCode).IsUnique();
        builder.Property(c => c.CustomerName).HasMaxLength(150).IsRequired();
        builder.Property(c => c.CreditLimit).HasPrecision(18, 2);
        builder.Property(c => c.CurrentBalance).HasPrecision(18, 2);
    }
}

public class InventoryItemConfiguration : IEntityTypeConfiguration<InventoryItem>
{
    public void Configure(EntityTypeBuilder<InventoryItem> builder)
    {
        builder.ToTable("Inventory");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).HasColumnName("ItemId");
        builder.Property(i => i.ItemSKU).HasMaxLength(30).IsRequired();
        builder.HasIndex(i => i.ItemSKU).IsUnique();
        builder.Property(i => i.ItemName).HasMaxLength(150).IsRequired();
        builder.Property(i => i.UnitPrice).HasPrecision(18, 2);
    }
}

public class SalesOrderConfiguration : IEntityTypeConfiguration<SalesOrder>
{
    public void Configure(EntityTypeBuilder<SalesOrder> builder)
    {
        builder.ToTable("SalesOrders");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Id).HasColumnName("OrderId");
        builder.Property(s => s.OrderNumber).HasMaxLength(30).IsRequired();
        builder.HasIndex(s => s.OrderNumber).IsUnique();
        builder.Property(s => s.OrderStatus).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(s => s.TotalAmount).HasPrecision(18, 2);
        builder.Property(s => s.TaxAmount).HasPrecision(18, 2);
        builder.Property(s => s.ShippingAmount).HasPrecision(18, 2);
        builder.Property(s => s.GrandTotal).HasPrecision(18, 2);

        builder.HasOne(s => s.Customer)
            .WithMany(c => c.SalesOrders)
            .HasForeignKey(s => s.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class SalesOrderDetailConfiguration : IEntityTypeConfiguration<SalesOrderDetail>
{
    public void Configure(EntityTypeBuilder<SalesOrderDetail> builder)
    {
        builder.ToTable("OrderDetails");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).HasColumnName("OrderDetailId");
        builder.Property(d => d.UnitPrice).HasPrecision(18, 2);
        builder.Property(d => d.DiscountAmount).HasPrecision(18, 2);
        builder.Property(d => d.LineTotal).HasPrecision(18, 2);

        builder.HasOne(d => d.SalesOrder)
            .WithMany(s => s.Details)
            .HasForeignKey(d => d.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(d => d.InventoryItem)
            .WithMany()
            .HasForeignKey(d => d.ItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Id).HasColumnName("InvoiceId");
        builder.Property(i => i.InvoiceNumber).HasMaxLength(30).IsRequired();
        builder.HasIndex(i => i.InvoiceNumber).IsUnique();
        builder.Property(i => i.InvoiceStatus).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(i => i.TotalAmount).HasPrecision(18, 2);
        builder.Property(i => i.BalanceDue).HasPrecision(18, 2);

        builder.HasOne(i => i.SalesOrder)
            .WithOne(s => s.Invoice)
            .HasForeignKey<Invoice>(i => i.OrderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.Customer)
            .WithMany(c => c.Invoices)
            .HasForeignKey(i => i.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("PaymentId");
        builder.Property(p => p.PaymentNumber).HasMaxLength(30).IsRequired();
        builder.HasIndex(p => p.PaymentNumber).IsUnique();
        builder.Property(p => p.PaymentAmount).HasPrecision(18, 2);
        builder.Property(p => p.PaymentMethod).HasMaxLength(30).IsRequired();

        builder.HasOne(p => p.Invoice)
            .WithMany(i => i.Payments)
            .HasForeignKey(p => p.InvoiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.Customer)
            .WithMany(c => c.Payments)
            .HasForeignKey(p => p.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
