using Exploration.Domain.TourExecutions;

namespace Exploration.Application.NarrationPlayback;

// The story of one key point in a session, in tour order. Story is null unless the tourist can
// listen to it now, so the audio and text of a key point are given out only once it is reached.
public sealed record ExecutionNarrationDto(Guid KeyPointId, string KeyPointName, NarrationStatus Status, PlayableNarrationDto? Story);
