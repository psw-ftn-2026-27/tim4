using Games.Application.DistrictParticipants;
using Games.Domain.DistrictParticipants;

namespace Games.Application.DistrictParticipation;

public sealed class DistrictParticipationService
{
    private readonly IDistrictParticipantRepository _participants;
    private readonly IUnitOfWork _unitOfWork;

    public DistrictParticipationService(IDistrictParticipantRepository participants, IUnitOfWork unitOfWork)
    {
        _participants = participants;
        _unitOfWork = unitOfWork;
    }

    public async Task SetNicknameAsync(Guid userId, SetDistrictNicknameDto content)
    {
        var participant = await _participants.GetByUserIdAsync(userId);
        if (participant is null)
        {
            _participants.Add(new DistrictParticipant(userId, content.Nickname));
        }
        else
        {
            participant.ChangeNickname(content.Nickname);
        }

        await _unitOfWork.SaveChangesAsync();
    }
}
