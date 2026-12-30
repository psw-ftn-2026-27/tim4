namespace Games.Application.DuelPlaying;

// The round as the player who asks sees it. While the round runs (HasEnded is false) it has a deadline and
// does not reveal the correct options, the other player's selection or the winner, only whether the other
// player has answered. PlayerSelection is the asking player's own answer, null while they have not answered.
// After the round, WinnerId stays null when nobody won it.
public sealed record DuelRoundDto(
    int Number,
    string Question,
    List<string> Options,
    bool HasEnded,
    DateTime? Deadline,
    List<int>? PlayerSelection,
    bool OtherPlayerAnswered,
    List<int>? OtherPlayerSelection,
    List<int>? CorrectOptions,
    Guid? WinnerId);
