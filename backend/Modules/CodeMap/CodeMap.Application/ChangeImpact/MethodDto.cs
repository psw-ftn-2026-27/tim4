namespace CodeMap.Application.ChangeImpact;

public sealed record MethodDto(string Id, string Module, string Name, string? File, int? Line);

public sealed record MethodImpactDto(MethodDto Method, List<ContractImpactDto> Impacts);
