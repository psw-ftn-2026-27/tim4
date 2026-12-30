using System.Text.Json;
using CodeMap.Application.ChangeImpact;
using CodeMap.Application.ModuleOverview;
using CodeMap.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

// Two uses, both over the folder with the built module assemblies:
//   map <folder>                             prints who calls each contract method
//   <folder> <files.json> <impact.json>      the pull request check
// It exits with an error and writes nothing when the analysis cannot be done.
if (args is ["map", var folder])
{
    PrintContractCallers(folder);
    return 0;
}

if (args.Length != 3)
{
    Console.Error.WriteLine("Usage: CodeMap.Cli map <assembly folder>");
    Console.Error.WriteLine("       CodeMap.Cli <assembly folder> <files.json> <impact.json>");
    return 2;
}

var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
var files = JsonSerializer.Deserialize<List<GitHubFile>>(File.ReadAllText(args[1]), json)!
    .Select(file => new ChangedFileDto(file.Filename, file.Patch, file.Changes))
    .ToList();

using var services = BuildServices(args[0]);
using var scope = services.CreateScope();
var report = scope.ServiceProvider.GetRequiredService<ChangeImpactQueries>().FindImpact(files);

File.WriteAllText(args[2], JsonSerializer.Serialize(report, json));
Console.WriteLine($"Affected contract methods: {report.Impacts.Count}, unchecked files: {report.UncheckedFiles.Count}");
return 0;

static ServiceProvider BuildServices(string assemblyFolder) =>
    new ServiceCollection()
        .AddCodeMapModule(Path.GetFullPath(assemblyFolder))
        .BuildServiceProvider();

static void PrintContractCallers(string assemblyFolder)
{
    using var services = BuildServices(assemblyFolder);
    using var scope = services.CreateScope();
    var contracts = scope.ServiceProvider.GetRequiredService<ModuleOverviewQueries>().GetContractCallers();

    Console.WriteLine("Contract methods and the other modules that call them.");
    Console.WriteLine("Not listed: methods no other module calls, and interfaces that other modules implement.");
    foreach (var module in contracts.GroupBy(contract => contract.Module))
    {
        Console.WriteLine($"\n{module.Key}.Contracts");
        foreach (var contract in module)
        {
            Console.WriteLine($"  {contract.Method}");
            foreach (var caller in contract.Callers)
            {
                Console.WriteLine($"    {caller.Module}: {string.Join(", ", caller.Methods)}");
            }
        }
    }
}

internal sealed record GitHubFile(string Filename, string? Patch, int Changes);
