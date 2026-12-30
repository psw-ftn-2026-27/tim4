namespace CodeMap.Application.ChangeImpact;

// A file of a pull request. Patch is null when GitHub does not show the changes.
public sealed record ChangedFileDto(string FileName, string? Patch, int Changes);
