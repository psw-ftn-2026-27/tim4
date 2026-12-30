using Games.Domain.DistrictParticipants;
using Shared.Tests;

namespace Games.Tests.Integration.Seeds;

internal static class DistrictParticipantSeed
{
    public static readonly DistrictParticipant Explorer = new(WellKnownUsers.Explorer, "Limanac");
    public static DistrictParticipant[] All => [Explorer];
}
