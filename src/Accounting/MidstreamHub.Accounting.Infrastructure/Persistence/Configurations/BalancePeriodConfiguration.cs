namespace MidstreamHub.Accounting.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MidstreamHub.Accounting.Domain.Entities;
using MidstreamHub.Accounting.Domain.Enums;

public class BalancePeriodConfiguration : IEntityTypeConfiguration<BalancePeriod>
{
    public void Configure(EntityTypeBuilder<BalancePeriod> builder)
    {
        builder.ToTable("BalancePeriods");

        builder.HasKey(bp => bp.Id);

        builder.Property(bp => bp.PeriodStart).IsRequired();
        builder.Property(bp => bp.PeriodEnd).IsRequired();
        builder.Property(bp => bp.NominationId).IsRequired();
        builder.Property(bp => bp.MovementId).IsRequired();
        builder.Property(bp => bp.PlannedVolumeAmount).HasPrecision(18, 4).IsRequired();
        builder.Property(bp => bp.ActualVolumeAmount).HasPrecision(18, 4).IsRequired();
        builder.Property(bp => bp.UnitOfMeasure).HasMaxLength(20).IsRequired();
        builder.Property(bp => bp.Variance).HasPrecision(18, 4).IsRequired();
        builder.Property(bp => bp.VariancePercent).HasPrecision(18, 4).IsRequired();
        builder.Property(bp => bp.Status).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(bp => bp.AdjustmentVolumeAmount).HasPrecision(18, 4);
        builder.Property(bp => bp.AdjustmentReason).HasMaxLength(500);

        builder.HasIndex(bp => bp.NominationId);
        builder.HasIndex(bp => bp.MovementId);
    }
}
