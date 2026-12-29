using System.Text.RegularExpressions;

namespace CodeMap.Domain;

// The changed lines of one file of a pull request, numbered as in the new version of the file.
public sealed partial class FileChange
{
    private readonly HashSet<int> _addedLines = [];

    // A removed line has no number in the new file, so it is remembered by the line that followed it.
    private readonly HashSet<int> _removalPoints = [];

    public string Path { get; }

    public FileChange(string path, string patch)
    {
        Path = path.Replace('\\', '/');

        var line = 0;
        foreach (var raw in patch.Split('\n'))
        {
            var text = raw.TrimEnd('\r');
            var hunk = HunkHeader().Match(text);
            if (hunk.Success)
            {
                line = int.Parse(hunk.Groups[1].Value);
            }
            else if (text.StartsWith('+'))
            {
                if (IsCode(text[1..]))
                {
                    _addedLines.Add(line);
                }
                line++;
            }
            else if (text.StartsWith('-'))
            {
                if (IsCode(text[1..]))
                {
                    _removalPoints.Add(line);
                }
            }
            else if (!text.StartsWith('\\'))
            {
                line++;
            }
        }
    }

    public bool Touches(MethodNode method)
    {
        if (!IsFileOf(method))
        {
            return false;
        }

        return method.Spans.Any(span =>
            _addedLines.Any(line => line >= span.First && line <= span.Last)
            // A removal right after the first line is inside; one before the first line is not.
            || _removalPoints.Any(line => line > span.First && line <= span.Last));
    }

    // The compiled code holds absolute paths, a pull request holds paths from the repository root.
    private bool IsFileOf(MethodNode method)
    {
        var file = method.File?.Replace('\\', '/');

        return file is not null
            && (file == Path || file.EndsWith("/" + Path, StringComparison.OrdinalIgnoreCase));
    }

    // Blank lines and comment lines do not change behaviour.
    private static bool IsCode(string text)
    {
        var trimmed = text.Trim();

        return trimmed.Length > 0
            && !trimmed.StartsWith("//")
            && !trimmed.StartsWith("/*")
            && trimmed != "*/";
    }

    [GeneratedRegex(@"^@@\s*-\d+(?:,\d+)?\s+\+(\d+)")]
    private static partial Regex HunkHeader();
}
