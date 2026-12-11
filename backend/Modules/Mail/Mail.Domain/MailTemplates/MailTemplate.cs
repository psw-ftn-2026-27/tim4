using System.Text.RegularExpressions;
using Shared.Domain.Exceptions;

namespace Mail.Domain.MailTemplates;

// The subject and body of a mail with places for data, written as {name}: "Ekipa {nazivEkipe}".
// The module that sends the mail owns its template; Fill puts the given data in their places.
public sealed record MailTemplate
{
    private static readonly Regex Placeholder = new(@"\{(\w+)\}");

    public string Subject { get; }
    public string Body { get; }

    public MailTemplate(string subject, string body)
    {
        Subject = subject;
        Body = body;
    }

    // A place whose data is missing or blank stops the mail, so no one gets a mail with a hole in it.
    public (string Subject, string Body) Fill(IReadOnlyDictionary<string, string> data)
    {
        return (FillText(Subject, data), FillText(Body, data));
    }

    private static string FillText(string text, IReadOnlyDictionary<string, string> data)
    {
        return Placeholder.Replace(text, match =>
        {
            var name = match.Groups[1].Value;
            if (!data.TryGetValue(name, out var value) || string.IsNullOrWhiteSpace(value))
            {
                throw new DomainException($"Mejlu nedostaje podatak za mesto {{{name}}} u šablonu.");
            }
            return value;
        });
    }
}
