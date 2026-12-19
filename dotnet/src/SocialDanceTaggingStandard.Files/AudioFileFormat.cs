using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;

namespace SocialDanceTaggingStandard.Files;

/// <summary>How <see cref="AudioFileFormats"/> opens the files of one or more extensions, and whether their tags can be
/// saved.</summary>
public sealed class AudioFileFormat
{
    private readonly Func<FileInfo, ISdtsContainer> _open;
    private readonly Func<FileInfo, ISdtsContainer> _openTagsOnly;

    private AudioFileFormat(Func<FileInfo, ISdtsContainer> open, Func<FileInfo, ISdtsContainer> openTagsOnly, bool isReadOnly)
    {
        _open = open;
        _openTagsOnly = openTagsOnly;
        IsReadOnly = isReadOnly;
    }

    /// <summary>True when the container of this format throws on <see cref="ISdtsContainer.Save"/>, so
    /// <see cref="AudioFileFormats.Edit{TRecord}"/> refuses the file before opening it.</summary>
    public bool IsReadOnly { get; }

    /// <summary>A format whose tags <paramref name="open"/> reads and saves. The caller of <see cref="Open"/> owns the
    /// returned container. <see cref="OpenTagsOnly"/> uses <paramref name="open"/> too.</summary>
    public static AudioFileFormat ReadWrite(Func<FileInfo, ISdtsContainer> open)
    {
        ArgumentNullException.ThrowIfNull(open);
        return new AudioFileFormat(open, open, isReadOnly: false);
    }

    /// <summary>A format whose tags <paramref name="open"/> reads and saves, and <paramref name="openTagsOnly"/> reads
    /// and saves without measuring the audio.</summary>
    public static AudioFileFormat ReadWrite(Func<FileInfo, ISdtsContainer> open, Func<FileInfo, ISdtsContainer> openTagsOnly)
    {
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(openTagsOnly);
        return new AudioFileFormat(open, openTagsOnly, isReadOnly: false);
    }

    /// <summary>A format whose tags <paramref name="open"/> reads but cannot save. <see cref="OpenTagsOnly"/> uses
    /// <paramref name="open"/> too.</summary>
    public static AudioFileFormat ReadOnly(Func<FileInfo, ISdtsContainer> open)
    {
        ArgumentNullException.ThrowIfNull(open);
        return new AudioFileFormat(open, open, isReadOnly: true);
    }

    /// <summary>A format whose tags <paramref name="open"/> reads but cannot save, and <paramref name="openTagsOnly"/>
    /// reads without measuring the audio.</summary>
    public static AudioFileFormat ReadOnly(Func<FileInfo, ISdtsContainer> open, Func<FileInfo, ISdtsContainer> openTagsOnly)
    {
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(openTagsOnly);
        return new AudioFileFormat(open, openTagsOnly, isReadOnly: true);
    }

    /// <summary>Opens <paramref name="file"/> in this format, whatever its extension.</summary>
    public ISdtsContainer Open(FileInfo file)
    {
        ArgumentNullException.ThrowIfNull(file);
        return _open(file);
    }

    /// <summary>Opens <paramref name="file"/> in this format for its tags; the audio properties of the container may be
    /// 0 and its stream facts unknown.</summary>
    public ISdtsContainer OpenTagsOnly(FileInfo file)
    {
        ArgumentNullException.ThrowIfNull(file);
        return _openTagsOnly(file);
    }
}
