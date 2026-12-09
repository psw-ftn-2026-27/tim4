using FluentAssertions;
using Mail.Domain.MailTemplates;
using Shared.Domain.Exceptions;
using Xunit;

namespace Mail.Tests.Unit.MailTemplates;

public sealed class MailTemplateTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Mail_missing_data_for_a_placeholder_cannot_be_composed(string? teamName)
    {
        var template = CreateGatheringTemplate();
        var data = new Dictionary<string, string> { ["vremeOkupljanja"] = "01.03.2027. u 18:00" };
        if (teamName is not null)
        {
            data["nazivEkipe"] = teamName;
        }

        var fill = () => template.Fill(data);

        fill.Should().Throw<DomainException>();
    }

    [Fact]
    public void Filled_template_carries_the_given_data_in_their_places()
    {
        var template = CreateGatheringTemplate();
        var data = new Dictionary<string, string>
        {
            ["nazivEkipe"] = "Vukovi",
            ["vremeOkupljanja"] = "01.03.2027. u 18:00"
        };

        var (subject, body) = template.Fill(data);

        subject.Should().Be("Okupljanje ekipe Vukovi");
        body.Should().Be("Ekipa Vukovi se okuplja 01.03.2027. u 18:00.");
    }

    private static MailTemplate CreateGatheringTemplate()
    {
        return new MailTemplate("Okupljanje ekipe {nazivEkipe}", "Ekipa {nazivEkipe} se okuplja {vremeOkupljanja}.");
    }
}
