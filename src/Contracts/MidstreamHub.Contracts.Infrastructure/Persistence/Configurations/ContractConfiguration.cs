namespace MidstreamHub.Contracts.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MidstreamHub.Contracts.Domain.Entities;
using MidstreamHub.Contracts.Domain.Enums;
using MidstreamHub.Domain.Common.ValueObjects;

public class ContractConfiguration : IEntityTypeConfiguration<Contract>
{
    public void Configure(EntityTypeBuilder<Contract> builder)
    {
        builder.ToTable("Contracts");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.ContractNumber)
            .IsRequired()
            .HasMaxLength(50);

        builder.HasIndex(c => c.ContractNumber)
            .IsUnique();

        builder.Property(c => c.CounterpartyId)
            .IsRequired();

        builder.Property(c => c.ProductCode)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(c => c.ContractType)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(c => c.EffectiveDate)
            .IsRequired();

        builder.Property(c => c.ExpirationDate)
            .IsRequired();

        builder.Property(c => c.Status)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.OwnsOne(c => c.MaxVolume, volumeBuilder =>
        {
            volumeBuilder.Property(v => v.Amount)
                .HasColumnName("MaxVolumeAmount")
                .HasPrecision(18, 4)
                .IsRequired();

            volumeBuilder.OwnsOne(v => v.UnitOfMeasure, uomBuilder =>
            {
                uomBuilder.Property(u => u.Code)
                    .HasColumnName("MaxVolumeUnitOfMeasure")
                    .HasMaxLength(20)
                    .IsRequired();

                uomBuilder.Ignore(u => u.Name);
                uomBuilder.Ignore(u => u.ConversionFactorToBbl);
            });
        });

        builder.Property(c => c.CreatedAt).IsRequired();
        builder.Property(c => c.UpdatedAt).IsRequired();
    }
}
