using Exploration.Domain.Tours;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Exploration.Infrastructure.Persistence.Tours;

internal static class TourConfiguration
{
    public static void ConfigureTours(this ModelBuilder modelBuilder)
    {
        ConfigureTour(modelBuilder.Entity<Tour>());
    }

    private static void ConfigureTour(EntityTypeBuilder<Tour> builder)
    {
        builder.Property(tour => tour.Name).HasMaxLength(200);
        builder.Property(tour => tour.Difficulty).HasConversion<string>().HasMaxLength(20);
        builder.Property(tour => tour.Status).HasConversion<string>().HasMaxLength(20);

        builder.OwnsOne(tour => tour.RecommendedGroupSize, groupSize =>
        {
            groupSize.Property(size => size.Min).HasDefaultValue(1);
            groupSize.Property(size => size.Max).HasDefaultValue(10);
        });
        builder.Navigation(tour => tour.RecommendedGroupSize).IsRequired();

        builder.OwnsOne(tour => tour.SourceZone, zone => zone.ToJson());

        builder.OwnsMany(tour => tour.TransportTimes, transportTimes =>
        {
            transportTimes.ToJson();
            transportTimes.Property(time => time.Transport).HasConversion<string>();
        });

        builder.OwnsMany(tour => tour.KeyPoints, keyPoints =>
        {
            keyPoints.ToJson();
            keyPoints.OwnsOne(keyPoint => keyPoint.Location);
            keyPoints.Navigation(keyPoint => keyPoint.Location).IsRequired();
            keyPoints.OwnsOne(keyPoint => keyPoint.Challenge, challenge =>
            {
                challenge.Property(bound => bound.Kind).HasConversion<string>();
            });
            keyPoints.OwnsMany(keyPoint => keyPoint.Details, details =>
            {
                details.OwnsOne(detail => detail.Frame);
                details.Navigation(detail => detail.Frame).IsRequired();
            });
            keyPoints.OwnsOne(keyPoint => keyPoint.Availability, ConfigureAvailability);
            keyPoints.Navigation(keyPoint => keyPoint.Availability).IsRequired(false);
            keyPoints.OwnsMany(keyPoint => keyPoint.Alternatives, alternatives =>
            {
                alternatives.OwnsOne(alternative => alternative.Location);
                alternatives.Navigation(alternative => alternative.Location).IsRequired();
                alternatives.OwnsOne(alternative => alternative.Availability, ConfigureAvailability);
                alternatives.Navigation(alternative => alternative.Availability).IsRequired(false);
            });
        });
    }

    // A key point and an alternative own the same kind of availability.
    private static void ConfigureAvailability<TOwner>(OwnedNavigationBuilder<TOwner, Availability> availability)
        where TOwner : class
    {
        availability.OwnsMany(conditions => conditions.Seasons);
        availability.OwnsMany(conditions => conditions.OpeningHours, openingHours =>
        {
            openingHours.Property(hours => hours.Day).HasConversion<string>();
        });
    }
}
