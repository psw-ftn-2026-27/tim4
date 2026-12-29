namespace Games.Application.DistrictParticipants;

public interface IDistrictParticipantReadRepository
{
    Task<Dictionary<Guid, string>> GetNicknamesAsync(IReadOnlyList<Guid> userIds);
}
