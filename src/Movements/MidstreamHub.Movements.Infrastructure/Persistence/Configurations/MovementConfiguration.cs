namespace MidstreamHub.Movements.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MidstreamHub.Movements.Domain.Entities;
using MidstreamHub.Movements.Domain.Enums;

public class MovementConfiguration : IEntityTypeConfiguration<Movement>
{
    public void Configure(EntityTypeBuilder<Movement> builder)
    {
        builder.ToTable("Movements");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.MovementNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(m => m.MovementNumber)
            .IsUnique();

        builder.Property(m => m.NominationId)
            .IsRequired();

        builder.HasIndex(m => m.NominationId);

        builder.OwnsOne(m => m.ContractReference, crBuilder =>
        {
            crBuilder.Property(cr => cr.Id)
                .HasColumnName("ContractId")
                .IsRequired();

            crBuilder.Property(cr => cr.ContractNumber)
                .HasColumnName("ContractNumber")
                .HasMaxLength(50)
                .IsRequired();
        });

        builder.OwnsOne(m => m.ProductCode, pcBuilder =>
        {
            pcBuilder.Property(pc => pc.Code)
                .HasColumnName("ProductCode")
                .HasMaxLength(20)
                .IsRequired();

            pcBuilder.Property(pc => pc.Name)
                .HasColumnName("ProductName")
                .HasMaxLength(100)
                .IsRequired();

            pcBuilder.Ignore(pc => pc.DefaultUnitOfMeasure);
        });

        builder.OwnsOne(m => m.ScheduledVolume, svBuilder =>
        {
            svBuilder.Property(v => v.Amount)
                .HasColumnName("ScheduledVolumeAmount")
                .HasPrecision(18, 4)
                .IsRequired();

            svBuilder.OwnsOne(v => v.UnitOfMeasure, uomBuilder =>
            {
                uomBuilder.Property(u => u.Code)
                    .HasColumnName("ScheduledVolumeUnitOfMeasure")
                    .HasMaxLength(20)
                    .IsRequired();

                uomBuilder.Ignore(u => u.Name);
                uomBuilder.Ignore(u => u.ConversionFactorToBbl);
            });
        });

        builder.OwnsOne(m => m.ActualVolume, avBuilder =>
        {
            avBuilder.Property(v => v.Amount)
                .HasColumnName("ActualVolumeAmount")
                .HasPrecision(18, 4);

            avBuilder.OwnsOne(v => v.UnitOfMeasure, uomBuilder =>
            {
                uomBuilder.Property(u => u.Code)
                    .HasColumnName("ActualVolumeUnitOfMeasure")
                    .HasMaxLength(20);

                uomBuilder.Ignore(u => u.Name);
                uomBuilder.Ignore(u => u.ConversionFactorToBbl);
            });
        });

        builder.Property(m => m.ScheduledDate)
            .IsRequired();

        builder.Property(m => m.ConfirmedDate);

        builder.Property(m => m.MeasurementGravity)
            .HasPrecision(18, 4);

        builder.Property(m => m.MeasurementTemperature)
            .HasPrecision(18, 4);

        builder.Property(m => m.ReceiptPoint)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(m => m.DeliveryPoint)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(m => m.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(m => m.RejectionReason)
            .HasMaxLength(500);

        builder.Property(m => m.CreatedAt).IsRequired();
        builder.Property(m => m.UpdatedAt).IsRequired();
    }
}
