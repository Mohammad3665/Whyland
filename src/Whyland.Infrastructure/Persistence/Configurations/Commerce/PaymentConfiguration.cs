namespace Whyland.Infrastructure.Persistence.Configurations.Commerce;

/// <summary>Maps a payment attempt against an order, including its gateway tracking number.</summary>
public sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    /// <summary>Maps <see cref="Payment"/> to its table, keys and constraints.</summary>
    /// <param name="builder">The builder for the entity.</param>
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments", SchemaConstants.Commerce);

        #region Properties

        builder.Property(x => x.PaymentMethod)
            .IsRequired();

        // Money columns must be decimal-compatible, never float/double
        builder.Property(x => x.Amount)
            .HasPrecision(18, 2);

        builder.Property(x => x.Status)
            .IsRequired()
            .HasDefaultValue(PaymentStatus.Pending);

        builder.Property(x => x.Authority)
            .HasMaxLength(Payment.MaxAuthorityLength);

        builder.Property(x => x.TrackingNumber)
            .HasMaxLength(Payment.MaxTrackingNumberLength);

        #endregion

        #region Indexes

        builder.HasIndex(x => x.OrderId);

        builder.HasIndex(x => x.Status);

        // The gateway reference must be unique when present
        builder.HasIndex(x => x.TrackingNumber)
            .IsUnique()
            .HasFilter($"\"{nameof(Payment.TrackingNumber)}\" IS NOT NULL");

        // The callback is resolved by the provider's handle, so it must be unique when present
        builder.HasIndex(x => x.Authority)
            .IsUnique()
            .HasFilter($"\"{nameof(Payment.Authority)}\" IS NOT NULL");

        #endregion

        #region Relations

        // Configured on the Order side (OrderConfiguration)

        #endregion
    }
}
