using SocialDanceTaggingStandard.Sync;

namespace SocialDanceTaggingStandard.Containers;

/// <summary>
/// A media-tag container: the standard frames + audio properties + save, plus access to its raw string
/// regions (TXXX / COMM). The storage axis of the SDTS gateway, format-neutral: the bindings implement it for ID3
/// (MP3, WAV, AIFF), MP4 and Vorbis comments (Ogg, FLAC). Standard frames are the portable subset SDTS needs; what a
/// format has beyond this stays on the concrete implementation.
/// </summary>
public interface ISdtsContainer : IDisposable
{
    /// <summary>The tag format the container stores its values in.</summary>
    TagFormat Format { get; }

    /// <summary>What the container can store and whether it saves.</summary>
    ContainerCapabilities Capabilities { get; }

    /// <summary>The user-text region (ID3 <c>TXXX</c>, MP4 <c>----:com.apple.iTunes</c>, Vorbis fields), keyed by name:
    /// the home of <c>SDTS_*</c> and private <c>FS_*</c> keys, with each value kept as a list.</summary>
    ISdtsListSource UserText { get; }

    /// <summary>The COMM-by-description region (the legacy MediaMonkey mirror keys). A container without comment
    /// descriptions throws <see cref="SdtsFieldNotSupportedException"/> on a write under a non-empty key.</summary>
    ISdtsSource Comments { get; }

    /// <summary>Title (TIT2).</summary>
    string? Title { get; set; }
    /// <summary>Performing artist(s) (TPE1).</summary>
    IReadOnlyList<string> Artists { get; set; }
    /// <summary>Album (TALB).</summary>
    string? Album { get; set; }
    /// <summary>Album artist(s) (TPE2).</summary>
    IReadOnlyList<string> AlbumArtists { get; set; }
    /// <summary>Composer(s) (TCOM).</summary>
    IReadOnlyList<string> Composers { get; set; }
    /// <summary>Author(s) of the words (TEXT).</summary>
    IReadOnlyList<string> Lyricists { get; set; }
    /// <summary>Languages of the words (TLAN), as ISO 639-2 codes; <c>zxx</c> marks a track without words.</summary>
    IReadOnlyList<string> LyricLanguages { get; set; }
    /// <summary>Record label(s) (TPUB).</summary>
    IReadOnlyList<string> Labels { get; set; }
    /// <summary>Genre values (TCON, plain text, never ID3v1 numeric codes).</summary>
    IReadOnlyList<string> Genres { get; set; }
    /// <summary>The genres of the container's own tag without the ID3v1, APEv2 or RIFF INFO genres that
    /// <see cref="Genres"/> falls back to in an ID3 container: the ID3v2 <c>TCON</c> values, a numeric ID3v1 code named as
    /// TagLib# names it. When an MP3 has no ID3v2 tag on disk, TagLib# fills the new tag from its other tags, so they are
    /// these genres. A container without such a fallback returns <see cref="Genres"/>.</summary>
    IReadOnlyList<string> StoredGenres => Genres;
    /// <summary>The track number without the total (ID3v2 <c>TRCK</c>, MP4 <c>trkn</c>, Vorbis <c>TRACKNUMBER</c>);
    /// null when unset or not a positive number.</summary>
    int? TrackNumber { get; }
    /// <summary>The disc number without the total (ID3v2 <c>TPOS</c>, MP4 <c>disk</c>, Vorbis <c>DISCNUMBER</c>); null
    /// when unset or not a positive number.</summary>
    int? DiscNumber { get; }
    /// <summary>Mood values (TMOO).</summary>
    IReadOnlyList<string> Moods { get; set; }
    /// <summary>Release year (TDRC); null when unset (0).</summary>
    int? Year { get; set; }
    /// <summary>Beats per minute (TBPM); null when unset (0).</summary>
    int? Bpm { get; set; }
    /// <summary>Content grouping (TIT1).</summary>
    string? Grouping { get; set; }
    /// <summary>The canonical user comment (empty-description COMM slot).</summary>
    string? Comment { get; set; }
    /// <summary>Popularity rating as the raw 0–255 POPM byte (owner <c>no@email</c>); null when unset.
    /// ID3 keeps every byte; MP4 and Ogg files keep the nearest half-star step, so the byte may read back changed
    /// (<see cref="PopmRating"/>).</summary>
    int? Rating { get; set; }

    /// <summary>The rating of every owner the container keeps, in stored order; <see cref="Rating"/> is the one of
    /// <see cref="PopmOwner.Default"/>.</summary>
    IReadOnlyList<OwnedRating> Ratings { get; }

    /// <summary>Sets the rating of <paramref name="owner"/> as a 0-255 POPM byte; null or 0 removes it. A container that
    /// keeps only <see cref="PopmOwner.Default"/> throws <see cref="SdtsFieldNotSupportedException"/> for any other
    /// owner (<see cref="ContainerCapabilities.HasRatingOwners"/>).</summary>
    void SetRating(PopmOwner owner, int? popmByte);

    /// <summary>The performers of the original recording (TOPE).</summary>
    IReadOnlyList<string> OriginalArtists { get; set; }
    /// <summary>The album of the original release (TOAL). MediaMonkey writes the original title there.</summary>
    string? OriginalAlbum { get; set; }
    /// <summary>The date or year of the original release (TDOR), as the file spells it.</summary>
    string? OriginalReleaseDate { get; set; }

    /// <summary>Involved-people credits (TIPL): production/technical roles → person. Vorbis comments and MP4 return
    /// them grouped by role, and a role with its own field in its ID3 spelling (<c>mixer</c> reads as <c>mix</c>).</summary>
    IReadOnlyList<InvolvedPerson> InvolvedPeople { get; set; }
    /// <summary>Musician credits (TMCL): instrument → person. The instrument is empty when the file names only
    /// the person.</summary>
    IReadOnlyList<MusicianCredit> MusicianCredits { get; set; }

    /// <summary>The file's filesystem identity, or null when the container is not file-backed.</summary>
    FileInfo? File { get; }
    /// <summary>Track duration (<see cref="TimeSpan.Zero"/> if unknown).</summary>
    TimeSpan Duration { get; }
    /// <summary>Audio bitrate in kbps (0 if unknown).</summary>
    int AudioBitrate { get; }
    /// <summary>Audio sample rate in Hz (0 if unknown).</summary>
    int SampleRate { get; }

    /// <summary>Every frame, atom or field of the tag in file order, duplicates kept, as it is in memory now. Read only:
    /// an entry is written through the region its <see cref="RawTagEntry.WritableRegion"/> names.</summary>
    IReadOnlyList<RawTagEntry> RawEntries { get; }

    /// <summary>Writes pending changes back to the backing store. A container that reads its format only throws
    /// <see cref="SdtsFieldNotSupportedException"/> with <see cref="RefusalReason.ReadOnlyFormat"/> and writes
    /// nothing.</summary>
    void Save();
}
