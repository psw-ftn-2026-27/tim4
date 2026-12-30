using Shared.Domain;
using Shared.Domain.Exceptions;

namespace Games.Domain.DistrictParticipants;

public sealed class DistrictParticipant : AggregateRoot
{
    public const int MaximumNicknameLength = 24;

    public Guid UserId { get; private set; }
    public string Nickname { get; private set; } = null!;

    private DistrictParticipant() { }

    public DistrictParticipant(Guid userId, string? nickname) : base(Guid.NewGuid())
    {
        UserId = userId;
        ChangeNickname(nickname);
    }

    public void ChangeNickname(string? nickname)
    {
        var value = nickname?.Trim();
        if (value is null || value.Length is < 2 or > MaximumNicknameLength ||
            !value.Any(char.IsLetterOrDigit) ||
            value.Any(character => !char.IsLetterOrDigit(character) && character is not (' ' or '-' or '_')))
        {
            throw new DomainException("Nadimak mora imati od 2 do 24 znaka. Koristite slova, brojeve, razmake, crtice ili donje crte.");
        }

        Nickname = value;
    }
}
