using Games.Domain.DistrictParticipants;

namespace Games.Application.DistrictParticipants;

public interface IDistrictParticipantRepository
{
    Task<DistrictParticipant?> GetByUserIdAsync(Guid userId);
    void Add(DistrictParticipant participant);
}
