using Games.Domain.DistrictParticipants;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Games.Infrastructure.Persistence.DistrictParticipants;

internal static class DistrictParticipantConfiguration
{
    public static void ConfigureDistrictParticipants(this ModelBuilder builder)
    {
        ConfigureParticipant(builder.Entity<DistrictParticipant>());
    }

    private static void ConfigureParticipant(EntityTypeBuilder<DistrictParticipant> participant)
    {
        participant.Property(item => item.Id).ValueGeneratedNever();
        participant.HasIndex(item => item.UserId).IsUnique();
        participant.Property(item => item.Nickname).HasMaxLength(DistrictParticipant.MaximumNicknameLength);
    }
}
