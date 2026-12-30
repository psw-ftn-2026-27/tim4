namespace CodeMap.Application.ModuleOverview;

public sealed record ModuleMapDto(
    List<string> Modules,
    List<ModuleLinkDto> Links,
    List<ContractUsageDto> MostUsed,
    List<ContractUsageDto> Unused,
    List<List<string>> Cycles);

public sealed record ModuleLinkDto(string From, string To, int CallCount, List<ContractMethodDto> Methods);

public sealed record ContractMethodDto(string Id, string Name);

public sealed record ContractUsageDto(string Module, ContractMethodDto Method, int CallCount, List<string> CallerModules);
