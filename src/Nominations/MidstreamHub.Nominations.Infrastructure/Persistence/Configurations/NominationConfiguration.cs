namespace MidstreamHub.Nominations.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MidstreamHub.Nominations.Domain.Entities;
using MidstreamHub.Nominations.Domain.Enums;

public class NominationConfiguration : IEntityTypeConfiguration<Nomination>
{
    public void Configure(EntityTypeBuilder<Nomination> builder)
    {
        builder.ToTable("Nominations");

        builder.HasKey(n => n.Id);

        builder.Property(n => n.NominationNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(n => n.NominationNumber)
            .IsUnique();

        builder.OwnsOne(n => n.ContractReference, crBuilder =>
        {
            crBuilder.Property(cr => cr.Id)
                .HasColumnName("ContractId")
                .IsRequired();

            crBuilder.Property(cr => cr.ContractNumber)
                .HasColumnName("ContractNumber")
                .HasMaxLength(50)
                .IsRequired();
        });

        builder.OwnsOne(n => n.ProductCode, pcBuilder =>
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

        builder.OwnsOne(n => n.NominatedVolume, volumeBuilder =>
        {
            volumeBuilder.Property(v => v.Amount)
                .HasColumnName("NominatedVolumeAmount")
                .HasPrecision(18, 4)
                .IsRequired();

            volumeBuilder.OwnsOne(v => v.UnitOfMeasure, uomBuilder =>
            {
                uomBuilder.Property(u => u.Code)
                    .HasColumnName("NominatedVolumeUnitOfMeasure")
                    .HasMaxLength(20)
                    .IsRequired();

                uomBuilder.Ignore(u => u.Name);
                uomBuilder.Ignore(u => u.ConversionFactorToBbl);
            });
        });

        builder.Property(n => n.NominationDate)
            .IsRequired();

        builder.Property(n => n.ScheduledDeliveryDate)
            .IsRequired();

        builder.Property(n => n.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(n => n.RejectionReason)
            .HasMaxLength(500);

        builder.Property(n => n.CreatedAt).IsRequired();
        builder.Property(n => n.UpdatedAt).IsRequired();
    }
}
