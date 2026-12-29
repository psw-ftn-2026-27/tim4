using CodeMap.Domain;
using Shared.Domain;
using Shared.Domain.Exceptions;

namespace CodeMap.Application.ChangeImpact;

public sealed class ChangeImpactQueries
{
    private readonly ICodeModelReader _codeModelReader;

    public ChangeImpactQueries(ICodeModelReader codeModelReader)
    {
        _codeModelReader = codeModelReader;
    }

    public ImpactReportDto FindImpact(IReadOnlyCollection<ChangedFileDto> files)
    {
        var code = files.Where(file => IsModuleCode(file.FileName) && file.Changes > 0).ToList();
        var changes = code
            .Where(file => file.Patch is not null)
            .Select(file => new FileChange(file.FileName, file.Patch!))
            .ToList();
        var unchecked_ = code.Where(file => file.Patch is null).Select(file => file.FileName).ToList();

        var impacts = _codeModelReader.Read().FindImpact(changes);

        return new ImpactReportDto(impacts.Select(ToDto).ToList(), unchecked_);
    }

    public PageResult<MethodDto> SearchMethods(string? text, string? module, int page, int pageSize)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var found = _codeModelReader.Read().Search(text, module);
        var items = found.Skip((page - 1) * pageSize).Take(pageSize).Select(ToDto).ToList();

        return new PageResult<MethodDto>(items, found.Count);
    }

    public MethodImpactDto GetMethodImpact(string methodId)
    {
        var model = _codeModelReader.Read();
        var method = model.Find(methodId) ?? throw new NotFoundException("Metoda nije pronađena.");

        return new MethodImpactDto(ToDto(method), model.FindImpactOf([method]).Select(ToDto).ToList());
    }

    // Test projects and migrations hold no behaviour another module depends on.
    private static bool IsModuleCode(string fileName) =>
        fileName.StartsWith("backend/Modules/", StringComparison.Ordinal)
        && fileName.EndsWith(".cs", StringComparison.Ordinal)
        && !fileName.Contains(".Tests/", StringComparison.Ordinal)
        && !fileName.Contains("/Migrations/", StringComparison.Ordinal);

    private static MethodDto ToDto(MethodNode method) =>
        new(method.Id, method.Module, method.DisplayName, FileName(method.File), method.FirstLine);

    private static ContractImpactDto ToDto(ContractImpact impact) =>
        new(
            impact.ContractMethod.Module,
            impact.ContractMethod.DisplayName,
            impact.Causes.Select(cause => cause.DisplayName).Distinct().ToList(),
            impact.CallSites
                .Select(site => new CallSiteDto(
                    site.Caller.Module, site.Caller.Id, site.Caller.DisplayName, FileName(site.File), site.Line))
                .ToList());

    // The compiled code may come from Windows or Linux, so both separators are cut.
    private static string? FileName(string? path) => path?[(path.LastIndexOfAny(['/', '\\']) + 1)..];
}
