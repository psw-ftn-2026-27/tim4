namespace CodeMap.Domain;

// All methods of the modules, who calls whom and what implements what. It is read from the
// compiled code, never changes and is not stored.
public sealed class CodeModel
{
    private readonly Dictionary<string, MethodNode> _methods;
    private readonly ILookup<string, Call> _callsTo;
    private readonly ILookup<string, string> _declarationsOf;
    private readonly ILookup<string, string> _implementationsOf;

    public CodeModel(IEnumerable<MethodNode> methods, IEnumerable<Call> calls, IEnumerable<Implementation> implementations)
    {
        _methods = methods.ToDictionary(method => method.Id);
        _callsTo = calls
            .Where(call => _methods.ContainsKey(call.CallerId) && _methods.ContainsKey(call.CalleeId))
            .ToLookup(call => call.CalleeId);

        var links = implementations
            .Where(link => _methods.ContainsKey(link.DeclarationId) && _methods.ContainsKey(link.ImplementationId))
            .ToList();
        _declarationsOf = links.ToLookup(link => link.ImplementationId, link => link.DeclarationId);
        _implementationsOf = links.ToLookup(link => link.DeclarationId, link => link.ImplementationId);
    }

    public IReadOnlyCollection<MethodNode> Methods => _methods.Values;

    public MethodNode? Find(string id) => _methods.GetValueOrDefault(id);

    public List<ContractImpact> FindImpact(IReadOnlyCollection<FileChange> changes) =>
        FindImpactOf(_methods.Values.Where(method => changes.Any(change => change.Touches(method))));

    public List<ContractImpact> FindImpactOf(IEnumerable<MethodNode> changed)
    {
        var causes = new Dictionary<string, List<MethodNode>>();
        foreach (var method in changed.OrderBy(method => method.DisplayName, StringComparer.Ordinal))
        {
            foreach (var contractId in ReachedContracts(method))
            {
                causes.TryAdd(contractId, []);
                causes[contractId].Add(method);
            }
        }

        return causes
            .Select(pair => new ContractImpact(_methods[pair.Key], pair.Value, ExternalCallSites(_methods[pair.Key])))
            // A contract method that no other module calls affects nobody.
            .Where(impact => impact.CallSites.Count > 0)
            .OrderBy(impact => impact.ContractMethod.DisplayName, StringComparer.Ordinal)
            .ToList();
    }

    // Methods the developer can search for, by type and method name.
    public List<MethodNode> Search(string? text, string? module) =>
        _methods.Values
            .Where(method => !method.IsGenerated)
            .Where(method => string.IsNullOrWhiteSpace(module) || method.Module == module)
            .Where(method => string.IsNullOrWhiteSpace(text)
                || method.DisplayName.Contains(text.Trim(), StringComparison.OrdinalIgnoreCase))
            .OrderBy(method => method.Module, StringComparer.Ordinal)
            .ThenBy(method => method.DisplayName, StringComparer.Ordinal)
            .ThenBy(method => method.Id, StringComparer.Ordinal)
            .ToList();

    public List<string> GetModules() =>
        _methods.Values.Select(method => method.Module).Distinct().Order(StringComparer.Ordinal).ToList();

    public List<ModuleLink> GetLinks() =>
        _methods.Values
            .Where(method => method.IsContract)
            .SelectMany(method => ExternalCallSites(method).Select(site => (From: site.Caller.Module, Method: method)))
            .GroupBy(call => (call.From, To: call.Method.Module))
            .Select(group => new ModuleLink(
                group.Key.From,
                group.Key.To,
                group.Count(),
                group.Select(call => call.Method).Distinct()
                    .OrderBy(method => method.DisplayName, StringComparer.Ordinal).ToList()))
            .OrderBy(link => link.From, StringComparer.Ordinal)
            .ThenBy(link => link.To, StringComparer.Ordinal)
            .ToList();

    // Contract interfaces implemented by other modules are left out: their owner calls them,
    // so "nobody else calls it" would say nothing about them.
    public List<ContractUsage> GetContractUsage()
    {
        var reversed = _methods.Values
            .Where(method => method.IsContract)
            .Where(method => _implementationsOf[method.Id].Any(id => _methods[id].Module != method.Module))
            .Select(method => (method.Module, method.TypeName))
            .ToHashSet();

        return _methods.Values
            .Where(method => method.IsContract && !reversed.Contains((method.Module, method.TypeName)))
            .Select(method =>
            {
                var sites = ExternalCallSites(method);
                return new ContractUsage(
                    method,
                    sites.Count,
                    sites.Select(site => site.Caller.Module).Distinct().Order(StringComparer.Ordinal).ToList());
            })
            .OrderByDescending(usage => usage.CallCount)
            .ThenBy(usage => usage.ContractMethod.DisplayName, StringComparer.Ordinal)
            .ToList();
    }

    // Sets of modules that can all reach each other through the arrows of the map.
    public List<List<string>> FindCycles()
    {
        var next = GetLinks().ToLookup(link => link.From, link => link.To);
        var reachable = GetModules().ToDictionary(module => module, module => Reachable(module, next));

        return reachable.Keys
            .Select(module => reachable.Keys
                .Where(other => reachable[module].Contains(other) && reachable[other].Contains(module))
                .ToList())
            .Where(cycle => cycle.Count > 1)
            .DistinctBy(cycle => string.Join(",", cycle))
            .ToList();
    }

    private static HashSet<string> Reachable(string start, ILookup<string, string> next)
    {
        var seen = new HashSet<string>();
        var queue = new Queue<string>(next[start]);
        while (queue.TryDequeue(out var module))
        {
            if (seen.Add(module))
            {
                foreach (var following in next[module])
                {
                    queue.Enqueue(following);
                }
            }
        }

        return seen;
    }

    // Breadth-first search backwards from a changed method, staying inside its module.
    private HashSet<string> ReachedContracts(MethodNode changed)
    {
        // A contract method is affected by its own change.
        if (changed.IsContract)
        {
            return [changed.Id];
        }

        var contracts = new HashSet<string>();
        var visited = new HashSet<string> { changed.Id };
        var queue = new Queue<MethodNode>([changed]);

        while (queue.TryDequeue(out var method))
        {
            var previous = _callsTo[method.Id].Select(call => call.CallerId).Concat(_declarationsOf[method.Id]);
            foreach (var id in previous)
            {
                var found = _methods[id];
                // Another module's interface implemented here (a job handler) does not affect its owner.
                if (found.Module != changed.Module || !visited.Add(id))
                {
                    continue;
                }

                if (found.IsContract)
                {
                    // Tracing stops at the first contract; whoever calls the callers is their concern.
                    contracts.Add(id);
                }
                else
                {
                    queue.Enqueue(found);
                }
            }
        }

        return contracts;
    }

    private List<CallSite> ExternalCallSites(MethodNode contract) =>
        _callsTo[contract.Id]
            .Select(call => new CallSite(_methods[call.CallerId], call.File, call.Line))
            .Where(site => site.Caller.Module != contract.Module)
            .Distinct()
            .OrderBy(site => site.Caller.Module, StringComparer.Ordinal)
            .ThenBy(site => site.File, StringComparer.Ordinal)
            .ThenBy(site => site.Line)
            .ToList();
}
