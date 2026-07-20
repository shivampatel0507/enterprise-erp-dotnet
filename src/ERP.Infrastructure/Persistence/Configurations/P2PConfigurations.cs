using ERP.Domain.Entities.P2P;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Infrastructure.Persistence.Configurations;

public class VendorConfiguration : IEntityTypeConfiguration<Vendor>
{
    public void Configure(EntityTypeBuilder<Vendor> builder)
    {
        builder.ToTable("Vendors");
        builder.HasKey(v => v.Id);
        builder.Property(v => v.Id).HasColumnName("VendorId");
        builder.Property(v => v.VendorCode).HasMaxLength(20).IsRequired();
        builder.HasIndex(v => v.VendorCode).IsUnique();
        builder.Property(v => v.VendorName).HasMaxLength(150).IsRequired();
        builder.Property(v => v.PaymentTerms).HasMaxLength(30).IsRequired();
    }
}

public class PurchaseRequisitionConfiguration : IEntityTypeConfiguration<PurchaseRequisition>
{
    public void Configure(EntityTypeBuilder<PurchaseRequisition> builder)
    {
        builder.ToTable("PurchaseRequisitions");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Id).HasColumnName("RequisitionId");
        builder.Property(r => r.RequisitionNumber).HasMaxLength(30).IsRequired();
        builder.HasIndex(r => r.RequisitionNumber).IsUnique();
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(r => r.TotalEstimatedCost).HasPrecision(18, 2);
    }
}

public class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrder>
{
    public void Configure(EntityTypeBuilder<PurchaseOrder> builder)
    {
        builder.ToTable("PurchaseOrders");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).HasColumnName("POId");
        builder.Property(p => p.PONumber).HasMaxLength(30).IsRequired();
        builder.HasIndex(p => p.PONumber).IsUnique();
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(p => p.TotalAmount).HasPrecision(18, 2);

        builder.HasOne(p => p.Vendor)
            .WithMany(v => v.PurchaseOrders)
            .HasForeignKey(p => p.VendorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(p => p.PurchaseRequisition)
            .WithMany()
            .HasForeignKey(p => p.RequisitionId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

public class PurchaseOrderDetailConfiguration : IEntityTypeConfiguration<PurchaseOrderDetail>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderDetail> builder)
    {
        builder.ToTable("PurchaseOrderDetails");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).HasColumnName("PODetailId");
        builder.Property(d => d.UnitPrice).HasPrecision(18, 2);
        builder.Property(d => d.LineTotal).HasPrecision(18, 2);

        builder.HasOne(d => d.PurchaseOrder)
            .WithMany(p => p.Details)
            .HasForeignKey(d => d.POId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(d => d.InventoryItem)
            .WithMany()
            .HasForeignKey(d => d.ItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class GoodsReceiptNoteConfiguration : IEntityTypeConfiguration<GoodsReceiptNote>
{
    public void Configure(EntityTypeBuilder<GoodsReceiptNote> builder)
    {
        builder.ToTable("GoodsReceiptNotes");
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id).HasColumnName("GRNId");
        builder.Property(g => g.GRNNumber).HasMaxLength(30).IsRequired();
        builder.HasIndex(g => g.GRNNumber).IsUnique();

        builder.HasOne(g => g.PurchaseOrder)
            .WithMany(p => p.GoodsReceiptNotes)
            .HasForeignKey(g => g.POId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(g => g.Vendor)
            .WithMany(v => v.GoodsReceiptNotes)
            .HasForeignKey(g => g.VendorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class GoodsReceiptDetailConfiguration : IEntityTypeConfiguration<GoodsReceiptDetail>
{
    public void Configure(EntityTypeBuilder<GoodsReceiptDetail> builder)
    {
        builder.ToTable("GoodsReceiptDetails");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Id).HasColumnName("GRNDetailId");

        builder.HasOne(d => d.GoodsReceiptNote)
            .WithMany(g => g.Details)
            .HasForeignKey(d => d.GRNId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(d => d.PurchaseOrderDetail)
            .WithMany()
            .HasForeignKey(d => d.PODetailId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.InventoryItem)
            .WithMany()
            .HasForeignKey(d => d.ItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class AccountsPayableInvoiceConfiguration : IEntityTypeConfiguration<AccountsPayableInvoice>
{
    public void Configure(EntityTypeBuilder<AccountsPayableInvoice> builder)
    {
        builder.ToTable("AccountsPayableInvoices");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).HasColumnName("APInvoiceId");
        builder.Property(a => a.APInvoiceNumber).HasMaxLength(30).IsRequired();
        builder.HasIndex(a => a.APInvoiceNumber).IsUnique();
        builder.Property(a => a.TotalAmount).HasPrecision(18, 2);
        builder.Property(a => a.MatchStatus).HasConversion<string>().HasMaxLength(30).IsRequired();

        builder.HasOne(a => a.PurchaseOrder)
            .WithMany(p => p.APInvoices)
            .HasForeignKey(a => a.POId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.GoodsReceiptNote)
            .WithMany()
            .HasForeignKey(a => a.GRNId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Vendor)
            .WithMany(v => v.APInvoices)
            .HasForeignKey(a => a.VendorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
