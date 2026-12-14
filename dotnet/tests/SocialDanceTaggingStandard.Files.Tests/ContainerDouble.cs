using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Sync;
using SocialDanceTaggingStandard.TestKit;

namespace SocialDanceTaggingStandard.Tests;

internal sealed class ContainerDouble : ISdtsContainer
{
    public ISdtsSource UserText { get; } = new InMemoryTagSource();
    public ISdtsSource Comments { get; } = new InMemoryTagSource();

    public string? Title { get; set; }
    public IReadOnlyList<string> Artists { get; set; } = [];
    public string? Album { get; set; }
    public IReadOnlyList<string> AlbumArtists { get; set; } = [];
    public IReadOnlyList<string> Composers { get; set; } = [];
    public IReadOnlyList<string> Lyricists { get; set; } = [];
    public IReadOnlyList<string> LyricLanguages { get; set; } = [];
    public IReadOnlyList<string> Labels { get; set; } = [];
    public IReadOnlyList<string> Genres { get; set; } = [];
    public IReadOnlyList<string> Moods { get; set; } = [];
    public int? Year { get; set; }
    public int? Bpm { get; set; }
    public string? Grouping { get; set; }
    public string? Comment { get; set; }
    public int? Rating { get; set; }
    public IReadOnlyList<InvolvedPerson> InvolvedPeople { get; set; } = [];
    public IReadOnlyList<MusicianCredit> MusicianCredits { get; set; } = [];

    public FileInfo? File => null;
    public TimeSpan Duration => TimeSpan.Zero;
    public int AudioBitrate => 0;
    public int SampleRate => 0;

    public bool IsSaved { get; private set; }
    public bool IsDisposed { get; private set; }
    public void Save() => IsSaved = true;
    public void Dispose() => IsDisposed = true;
}
