namespace CodeMap.Application.ModuleOverview;

public sealed record ContractCallersDto(string Module, string Method, List<ModuleCallersDto> Callers);

public sealed record ModuleCallersDto(string Module, List<string> Methods);
