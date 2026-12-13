using SocialDanceTaggingStandard.Files;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Mp4;
using SocialDanceTaggingStandard.TestKit;
using SocialDanceTaggingStandard.Vorbis;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

public sealed class AudioFileFormatsTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-files-");

    public void Dispose() => _directory.Delete(recursive: true);

    [Theory]
    [InlineData("song.mp3", typeof(Id3File))]
    [InlineData("SONG.MP3", typeof(Id3File))]
    [InlineData("song.m4a", typeof(Mp4File))]
    [InlineData("song.opus", typeof(OggFile))]
    [InlineData("song.flac", typeof(FlacFile))]
    public void Open_PicksTheContainerByExtension(string name, Type expected)
    {
        using ISdtsContainer container = AudioFileFormats.Default.Open(Create(name));

        Assert.IsType(expected, container);
    }

    [Theory]
    [InlineData("song.mp3")]
    [InlineData("song.m4a")]
    [InlineData("song.opus")]
    [InlineData("song.flac")]
    public void OneCodePath_RoundTripsARecord_InEveryFormat(string name)
    {
        FileInfo file = Create(name);

        SdtsFile.Edit(file, sdts =>
        {
            sdts.Dances = ["Lindy Hop", "Balboa"];
            sdts.Genre = ["Swing", "Hot Jazz"];
            sdts.Bpm = 180;
            sdts.Gates = sdts.Gates.WithGate(FieldIds.Bpm, 1);
            sdts.Container.Artists = ["Ella Fitzgerald", "Louis Armstrong"];
            sdts.Container.Composers = ["George Gershwin"];
            sdts.Container.Lyricists = ["Ira Gershwin"];
            sdts.Container.Labels = ["Verve", "Decca"];
            sdts.Container.InvolvedPeople = [new("producer", "Norman Granz"), new("mix", "A B"), new("mastering engineer", "C D")];
            sdts.Container.MusicianCredits = [new("piano", "Oscar Peterson"), new("bass", "Ray Brown")];
        });

        using SdtsFile read = SdtsFile.Open(file);
        Assert.Equal(["Lindy Hop", "Balboa"], read.Dances);
        Assert.Equal(["Swing", "Hot Jazz"], read.Genre);
        Assert.Equal(180, read.Bpm);
        Assert.True(read.Gates.IsConfirmed(FieldIds.Bpm));
        Assert.Equal(["Ella Fitzgerald", "Louis Armstrong"], read.Container.Artists);
        Assert.Equal(["George Gershwin"], read.Container.Composers);
        Assert.Equal(["Ira Gershwin"], read.Container.Lyricists);
        Assert.Equal(["Verve", "Decca"], read.Container.Labels);
        Assert.Equal([new("producer", "Norman Granz"), new("mix", "A B"), new("mastering engineer", "C D")], read.Container.InvolvedPeople);
        Assert.Equal([new("piano", "Oscar Peterson"), new("bass", "Ray Brown")], read.Container.MusicianCredits);
    }

    [Theory]
    [InlineData("song.mp3")]
    [InlineData("song.m4a")]
    [InlineData("song.opus")]
    [InlineData("song.flac")]
    public void ADerivedRecord_OpensEveryFormat(string name)
    {
        FileInfo file = Create(name);

        AudioFileFormats.Default.Edit(file, container => new ExtendedFile(container), extended =>
        {
            extended.Cue = "break";
            extended.Dances = ["Balboa"];
        });

        using ExtendedFile read = AudioFileFormats.Default.Open(file, container => new ExtendedFile(container));
        Assert.Equal("break", read.Cue);
        Assert.Equal(["Balboa"], read.Dances);
    }

    [Fact]
    public void With_AddsAFormat_WithoutChangingTheOriginal()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.aiff"));
        var opened = new ContainerDouble();

        AudioFileFormats extended = AudioFileFormats.Default.With([".aiff"], _ => opened);

        Assert.Same(opened, extended.Open(file));
        Assert.True(extended.Supports(file));
        Assert.Contains(".mp3", extended.Extensions);
        Assert.False(AudioFileFormats.Default.Supports(file));
        Assert.Throws<NotSupportedException>(() => AudioFileFormats.Default.Open(file));
    }

    [Fact]
    public void With_ReplacesTheFormatOfAKnownExtension()
    {
        var opened = new ContainerDouble();

        AudioFileFormats replaced = AudioFileFormats.Default.With([".MP3"], _ => opened);

        Assert.Same(opened, replaced.Open(new FileInfo("song.mp3")));
        Assert.Equal(AudioFileFormats.Default.Extensions.Count, replaced.Extensions.Count);
    }

    [Theory]
    [InlineData("")]
    [InlineData(".")]
    [InlineData("aiff")]
    public void With_RefusesAnExtensionWithoutALeadingDot(string extension) =>
        Assert.Throws<ArgumentException>(() => AudioFileFormats.Default.With([extension], _ => new ContainerDouble()));

    [Fact]
    public void AFailedWrap_ClosesTheContainer()
    {
        var opened = new ContainerDouble();
        AudioFileFormats formats = AudioFileFormats.Default.With([".aiff"], _ => opened);

        Assert.Throws<InvalidOperationException>(() =>
            formats.Open<SdtsFile>(new FileInfo("song.aiff"), _ => throw new InvalidOperationException()));

        Assert.True(opened.IsDisposed);
    }

    [Fact]
    public void AFailedMutation_SavesNothing()
    {
        var opened = new ContainerDouble();
        AudioFileFormats formats = AudioFileFormats.Default.With([".aiff"], _ => opened);

        Assert.Throws<InvalidOperationException>(() =>
            formats.Edit(new FileInfo("song.aiff"), container => new SdtsFile(container), _ => throw new InvalidOperationException()));

        Assert.False(opened.IsSaved);
        Assert.True(opened.IsDisposed);
    }

    private FileInfo Create(string name)
    {
        var file = new FileInfo(Path.Join(_directory.FullName, name));
        switch (file.Extension.ToUpperInvariant())
        {
            case ".MP3":
                SyntheticMp3.Write(file);
                break;
            case ".M4A":
                SyntheticMp4.Write(file);
                break;
            case ".FLAC":
                SyntheticFlac.Write(file);
                break;
            default:
                SyntheticOpus.Write(file);
                break;
        }

        return file;
    }

    /// <summary>The shape of a downstream standard: a record derived from <see cref="SdtsFile"/> with private keys.</summary>
    private sealed class ExtendedFile(ISdtsContainer container) : SdtsFile(container)
    {
        private static readonly Id3UserTextDescription CueKey = new("XX_CUE");

        public string? Cue { get => GetScalar(CueKey); set => SetScalar(CueKey, value); }
    }
}
