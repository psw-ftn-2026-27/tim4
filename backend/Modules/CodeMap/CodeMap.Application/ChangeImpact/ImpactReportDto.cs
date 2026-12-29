namespace CodeMap.Application.ChangeImpact;

public sealed record ImpactReportDto(List<ContractImpactDto> Impacts, List<string> UncheckedFiles);

public sealed record ContractImpactDto(
    string Module, string ContractMethod, List<string> Causes, List<CallSiteDto> CallSites);

// File is the file name without folders.
public sealed record CallSiteDto(string Module, string MethodId, string Method, string? File, int Line);
