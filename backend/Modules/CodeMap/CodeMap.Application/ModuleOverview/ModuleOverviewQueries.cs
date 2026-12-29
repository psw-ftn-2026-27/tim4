using CodeMap.Domain;

namespace CodeMap.Application.ModuleOverview;

public sealed class ModuleOverviewQueries
{
    private const int MostUsedCount = 10;

    private readonly ICodeModelReader _codeModelReader;

    public ModuleOverviewQueries(ICodeModelReader codeModelReader)
    {
        _codeModelReader = codeModelReader;
    }

    public ModuleMapDto GetModuleMap()
    {
        var model = _codeModelReader.Read();
        var usage = model.GetContractUsage();

        return new ModuleMapDto(
            model.GetModules(),
            model.GetLinks()
                .Select(link => new ModuleLinkDto(
                    link.From, link.To, link.CallCount, link.Methods.Select(ToDto).ToList()))
                .ToList(),
            usage.Where(entry => entry.CallCount > 0).Take(MostUsedCount).Select(ToDto).ToList(),
            usage.Where(entry => entry.CallCount == 0).Select(ToDto).ToList(),
            model.FindCycles());
    }

    // Every contract method another module calls, with the methods that call it.
    public List<ContractCallersDto> GetContractCallers()
    {
        var model = _codeModelReader.Read();

        return model.FindImpactOf(model.Methods.Where(method => method.IsContract))
            .Select(impact => new ContractCallersDto(
                impact.ContractMethod.Module,
                impact.ContractMethod.DisplayName,
                impact.CallSites
                    .GroupBy(site => site.Caller.Module)
                    .Select(group => new ModuleCallersDto(
                        group.Key, group.Select(site => site.Caller.DisplayName).Distinct().ToList()))
                    .ToList()))
            .OrderBy(contract => contract.Module, StringComparer.Ordinal)
            .ThenBy(contract => contract.Method, StringComparer.Ordinal)
            .ToList();
    }

    private static ContractUsageDto ToDto(ContractUsage usage) =>
        new(usage.ContractMethod.Module, ToDto(usage.ContractMethod), usage.CallCount, usage.CallerModules.ToList());

    private static ContractMethodDto ToDto(MethodNode method) => new(method.Id, method.DisplayName);
}
