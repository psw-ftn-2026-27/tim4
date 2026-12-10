namespace Exploration.Application.NarrationAuthoring;

public sealed record KeyPointNarrationDto(Guid Id, Guid KeyPointId, Guid? ActiveTakeId, List<NarrationTakeDto> Takes);
