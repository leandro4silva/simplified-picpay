using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PicPaySimplificado.Domain.Entities;

namespace PicPaySimplificado.Infra.Data.EF.Configurations;

public class TransferConfiguration : IEntityTypeConfiguration<Transfer>
{
    public void Configure(EntityTypeBuilder<Transfer> builder)
    {
        builder.ToTable("transfers");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Value)
            .HasColumnName("value")
            .HasColumnType("numeric(18,2)")
            .IsRequired();

        builder.Property(x => x.PayerId)
            .HasColumnName("payer_id")
            .IsRequired();

        builder.Property(x => x.PayeeId)
            .HasColumnName("payee_id")
            .IsRequired();

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .IsRequired();

        builder.HasOne(x => x.Payer)
            .WithMany()
            .HasForeignKey(x => x.PayerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Payee)
            .WithMany()
            .HasForeignKey(x => x.PayeeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
