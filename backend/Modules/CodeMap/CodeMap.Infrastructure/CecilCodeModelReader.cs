using CodeMap.Application;
using CodeMap.Domain;
using Mono.Cecil;
using Mono.Cecil.Cil;

namespace CodeMap.Infrastructure;

// Reads compiled assemblies and their symbols. The module of a type is the first part of its
// namespace after rootNamespace, and an interface in <Module>.Contracts is a contract. References
// are matched by name and signature, so no assembly is ever resolved from another one.
internal sealed class CecilCodeModelReader : ICodeModelReader
{
    private readonly Lazy<CodeModel> _model;

    public CecilCodeModelReader(Func<IReadOnlyList<string>> assemblyFiles, string rootNamespace = "")
    {
        _model = new Lazy<CodeModel>(() => Build(assemblyFiles(), rootNamespace));
    }

    // Read once: the code cannot change while the application runs.
    public CodeModel Read() => _model.Value;

    // The layer assemblies of every module found in the folder, a module being anything with contracts.
    public static List<string> ModuleAssemblies(string folder)
    {
        var modules = Directory.GetFiles(folder, "*.Contracts.dll")
            .Select(file => Path.GetFileName(file)[..^".Contracts.dll".Length]);

        return modules
            .SelectMany(module => new[] { "", ".Api", ".Application", ".Contracts", ".Domain", ".Infrastructure" }
                .Select(layer => Path.Combine(folder, $"{module}{layer}.dll")))
            .Where(File.Exists)
            .ToList();
    }

    private static CodeModel Build(IReadOnlyList<string> files, string rootNamespace)
    {
        if (files.Count == 0)
        {
            throw new InvalidOperationException("No module assembly was found.");
        }

        var assemblies = files
            .Select(file => AssemblyDefinition.ReadAssembly(file, new ReaderParameters { ReadSymbols = true }))
            .ToList();
        try
        {
            var types = assemblies.SelectMany(assembly => assembly.MainModule.GetTypes()).ToList();
            return new ModelBuilder(types, rootNamespace).Build();
        }
        finally
        {
            assemblies.ForEach(assembly => assembly.Dispose());
        }
    }

    private sealed class ModelBuilder
    {
        private readonly string _rootNamespace;
        private readonly Dictionary<string, TypeDefinition> _types = [];
        private readonly Dictionary<string, MethodDefinition> _methods = [];

        // Async and iterator code, by the method that the developer wrote.
        private readonly Dictionary<string, MethodDefinition> _stateMachines = [];

        // Lambdas and local functions, by a method that refers to them.
        private readonly Dictionary<string, MethodDefinition> _referrers = [];

        public ModelBuilder(IEnumerable<TypeDefinition> types, string rootNamespace)
        {
            _rootNamespace = rootNamespace;
            foreach (var type in types.Where(type => ModuleOf(type) is not null))
            {
                _types[type.FullName] = type;
                foreach (var method in type.Methods)
                {
                    _methods[Id(method)] = method;
                }
            }
        }

        public CodeModel Build()
        {
            FindMovedCode();

            var owners = _methods.ToDictionary(pair => pair.Key, pair => Id(Owner(pair.Value)));
            var spans = new Dictionary<string, List<LineSpan>>();
            var files = new Dictionary<string, string>();
            var calls = new List<Call>();

            foreach (var (id, method) in _methods)
            {
                var owner = owners[id];
                var points = method.DebugInformation.SequencePoints.Where(point => !point.IsHidden).ToList();
                if (points.Count > 0)
                {
                    spans.TryAdd(owner, []);
                    spans[owner].AddRange(points.Select(point => new LineSpan(point.StartLine, point.EndLine)));
                    files[owner] = points[0].Document.Url;
                }

                calls.AddRange(CallsOf(method, owner, owners));
            }

            var nodes = owners.Values.Distinct()
                .Select(id => ToNode(id, _methods[id], files.GetValueOrDefault(id), spans.GetValueOrDefault(id) ?? []))
                .ToList();

            return new CodeModel(nodes, calls, _types.Values.SelectMany(Implementations));
        }

        private IEnumerable<Call> CallsOf(MethodDefinition method, string owner, Dictionary<string, string> owners)
        {
            if (!method.HasBody)
            {
                yield break;
            }

            string? file = null;
            var line = 0;
            foreach (var instruction in method.Body.Instructions)
            {
                var point = method.DebugInformation.GetSequencePoint(instruction);
                if (point is { IsHidden: false })
                {
                    (file, line) = (point.Document.Url, point.StartLine);
                }

                // Also a method passed as a delegate or named in an expression tree counts as called.
                if (instruction.Operand is MethodReference reference
                    && owners.TryGetValue(Id(reference), out var callee)
                    && callee != owner)
                {
                    yield return new Call(owner, callee, file, line);
                }
            }
        }

        private void FindMovedCode()
        {
            foreach (var method in _methods.Values)
            {
                var stateMachine = method.CustomAttributes
                    .FirstOrDefault(attribute => attribute.AttributeType.Name.EndsWith("StateMachineAttribute")
                        && attribute.ConstructorArguments.Count == 1)
                    ?.ConstructorArguments[0].Value as TypeReference;
                if (stateMachine is not null)
                {
                    _stateMachines[stateMachine.GetElementType().FullName] = method;
                }

                if (!method.HasBody)
                {
                    continue;
                }

                foreach (var instruction in method.Body.Instructions)
                {
                    if (instruction.Operand is MethodReference reference
                        && _methods.TryGetValue(Id(reference), out var target)
                        && target != method
                        && target.Name.StartsWith('<'))
                    {
                        _referrers.TryAdd(Id(target), method);
                    }
                }
            }
        }

        // The method the developer wrote that holds the code of the given one.
        private MethodDefinition Owner(MethodDefinition method)
        {
            var current = method;
            var seen = new HashSet<MethodDefinition>();
            while (seen.Add(current))
            {
                if (_stateMachines.TryGetValue(current.DeclaringType.FullName, out var written))
                {
                    current = written;
                }
                else if (current.Name.StartsWith('<') && _referrers.TryGetValue(Id(current), out var referrer))
                {
                    current = referrer;
                }
                else
                {
                    break;
                }
            }

            return current;
        }

        private MethodNode ToNode(string id, MethodDefinition method, string? file, List<LineSpan> spans)
        {
            var type = method.DeclaringType;
            var typeName = type.Name.Split('`')[0];
            var isContract = type.IsInterface && LayerOf(type) == "Contracts";
            var isGenerated = method.Name.StartsWith('<')
                || typeName.StartsWith('<')
                || method.CustomAttributes.Any(attribute => attribute.AttributeType.Name == "CompilerGeneratedAttribute")
                || (!isContract && spans.Count == 0 && !method.IsAbstract);
            // A method body is one block of lines; a constructor's parts lie apart.
            var lines = method.IsConstructor || spans.Count == 0
                ? spans
                : [new LineSpan(spans.Min(span => span.First), spans.Max(span => span.Last))];

            return new MethodNode(
                id, ModuleOf(type)!, typeName, method.IsConstructor ? "constructor" : method.Name,
                file, lines, isContract, isGenerated);
        }

        private IEnumerable<Implementation> Implementations(TypeDefinition type)
        {
            if (type.IsInterface)
            {
                yield break;
            }

            var declarations = type.Interfaces
                .Select(implemented => Find(implemented.InterfaceType))
                .OfType<TypeDefinition>()
                .SelectMany(declaration => declaration.Methods);
            foreach (var declaration in declarations)
            {
                var body = SelfAndBases(type)
                    .SelectMany(candidate => candidate.Methods)
                    .FirstOrDefault(method => method.Overrides.Any(replaced => Id(replaced) == Id(declaration))
                        || (method.IsVirtual && SameSignature(method, declaration)));
                if (body is not null)
                {
                    yield return new Implementation(Id(declaration), Id(body));
                }
            }

            foreach (var method in type.Methods.Where(method => method.IsVirtual && !method.IsNewSlot))
            {
                var replaced = SelfAndBases(type).Skip(1)
                    .SelectMany(candidate => candidate.Methods)
                    .FirstOrDefault(candidate => candidate.IsVirtual && SameSignature(method, candidate));
                if (replaced is not null)
                {
                    yield return new Implementation(Id(replaced), Id(method));
                }
            }
        }

        private IEnumerable<TypeDefinition> SelfAndBases(TypeDefinition type)
        {
            for (var current = type; current is not null; current = current.BaseType is null ? null : Find(current.BaseType))
            {
                yield return current;
            }
        }

        private TypeDefinition? Find(TypeReference reference) => _types.GetValueOrDefault(reference.GetElementType().FullName);

        private static bool SameSignature(MethodReference left, MethodReference right) =>
            left.Name == right.Name && Parameters(left) == Parameters(right);

        private static string Id(MethodReference reference)
        {
            var method = reference.GetElementMethod();
            var arity = method.HasGenericParameters ? $"`{method.GenericParameters.Count}" : "";

            return $"{method.DeclaringType.GetElementType().FullName}::{method.Name}{arity}({Parameters(method)})";
        }

        private static string Parameters(MethodReference method) =>
            string.Join(",", method.Parameters.Select(parameter => Describe(parameter.ParameterType)));

        // A generic parameter is written by its position, the same in a definition and in a reference.
        private static string Describe(TypeReference type) => type switch
        {
            GenericParameter parameter => (parameter.Type == GenericParameterType.Method ? "!!" : "!") + parameter.Position,
            GenericInstanceType generic =>
                $"{generic.ElementType.FullName}<{string.Join(",", generic.GenericArguments.Select(Describe))}>",
            ArrayType array => Describe(array.ElementType) + "[]",
            ByReferenceType reference => Describe(reference.ElementType) + "&",
            _ => type.FullName
        };

        // "Payment.Domain.Purchases" under an empty root: module "Payment", layer "Domain".
        private string[] NamespaceParts(TypeDefinition type)
        {
            var outer = type;
            while (outer.DeclaringType is not null)
            {
                outer = outer.DeclaringType;
            }

            var name = outer.Namespace;
            if (_rootNamespace.Length > 0)
            {
                name = name.StartsWith(_rootNamespace + ".") ? name[(_rootNamespace.Length + 1)..] : "";
            }
            // Source generators put code into namespaces such as System.*, which are not modules.
            else if (name.Split('.')[0] != type.Module.Assembly.Name.Name.Split('.')[0])
            {
                name = "";
            }

            return name.Split('.', StringSplitOptions.RemoveEmptyEntries);
        }

        private string? ModuleOf(TypeDefinition type) => NamespaceParts(type).FirstOrDefault();

        private string? LayerOf(TypeDefinition type) => NamespaceParts(type).Skip(1).FirstOrDefault();
    }
}
