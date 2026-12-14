using Exploration.Domain.KeyPointNarrations;
using FluentAssertions;
using Shared.Domain.Exceptions;
using Xunit;

namespace Exploration.Tests.Unit.KeyPointNarrations;

public class AudioFileTests
{
    public static TheoryData<byte[], string> AudioFormats => new()
    {
        { [0x1A, 0x45, 0xDF, 0xA3, 0x01], "audio/webm" },
        { "OggS\0"u8.ToArray(), "audio/ogg" },
        { "ID3\u0004"u8.ToArray(), "audio/mpeg" },
        { [0xFF, 0xFB, 0x90, 0x00], "audio/mpeg" },
        { "RIFF\0\0\0\0WAVEfmt "u8.ToArray(), "audio/wav" },
        { "\0\0\0\u0018ftypM4A "u8.ToArray(), "audio/mp4" }
    };

    [Theory]
    [MemberData(nameof(AudioFormats))]
    public void Audio_file_is_recognized_by_its_content(byte[] content, string contentType)
    {
        var audio = new AudioFile(content);

        audio.ContentType.Should().Be(contentType);
    }

    [Fact]
    public void File_whose_content_is_not_audio_is_rejected()
    {
        var create = () => new AudioFile("ovo nije zvuk"u8.ToArray());

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Empty_file_is_rejected()
    {
        var create = () => new AudioFile([]);

        create.Should().Throw<DomainException>();
    }

    [Fact]
    public void Audio_file_larger_than_five_megabytes_is_rejected()
    {
        var content = new byte[AudioFile.MaximumSizeInBytes + 1];
        content[0] = 0x1A;
        content[1] = 0x45;
        content[2] = 0xDF;
        content[3] = 0xA3;

        var create = () => new AudioFile(content);

        create.Should().Throw<DomainException>();
    }
}
