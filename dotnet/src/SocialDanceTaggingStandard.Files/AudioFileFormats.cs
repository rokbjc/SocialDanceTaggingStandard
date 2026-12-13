using System.Collections.Frozen;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Mp4;
using SocialDanceTaggingStandard.Vorbis;

namespace SocialDanceTaggingStandard.Files;

/// <summary>
/// The file formats a program can open, keyed by file extension. An instance never changes: <see cref="With"/> returns
/// a copy, so a consumer with its own formats keeps its own instance and does not affect other users of the library.
/// </summary>
public sealed class AudioFileFormats
{
    private const char ExtensionStart = '.';

    private readonly FrozenDictionary<string, Func<FileInfo, ISdtsContainer>> _openers;

    private AudioFileFormats(IEnumerable<KeyValuePair<string, Func<FileInfo, ISdtsContainer>>> openers) =>
        _openers = openers.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    /// <summary>MP3, MP4 (<c>.m4a</c>, <c>.m4b</c>, <c>.mp4</c>), Ogg (<c>.opus</c>, <c>.ogg</c>) and FLAC.</summary>
    public static AudioFileFormats Default { get; } = new AudioFileFormats([])
        .With([".mp3"], file => new Id3File(file))
        .With([".m4a", ".m4b", ".mp4"], file => new Mp4File(file))
        .With([".opus", ".ogg"], file => new OggFile(file))
        .With([".flac"], file => new FlacFile(file));

    /// <summary>The extensions with the leading dot, in no particular order.</summary>
    public IReadOnlyCollection<string> Extensions => _openers.Keys;

    /// <summary>Whether the extension of <paramref name="file"/> has a format. The file is not read.</summary>
    public bool Supports(FileInfo file)
    {
        ArgumentNullException.ThrowIfNull(file);
        return _openers.ContainsKey(file.Extension);
    }

    /// <summary>A copy in which <paramref name="open"/> opens <paramref name="extensions"/>, also where this instance
    /// already has a format for one of them.</summary>
    /// <param name="extensions">File extensions with the leading dot, for example <c>.aiff</c>.</param>
    /// <param name="open">Opens a file. The caller of <see cref="Open(FileInfo)"/> owns the returned container.</param>
    public AudioFileFormats With(IEnumerable<string> extensions, Func<FileInfo, ISdtsContainer> open)
    {
        ArgumentNullException.ThrowIfNull(extensions);
        ArgumentNullException.ThrowIfNull(open);

        var openers = new Dictionary<string, Func<FileInfo, ISdtsContainer>>(_openers, StringComparer.OrdinalIgnoreCase);
        foreach (string extension in extensions)
        {
            if (extension is not [ExtensionStart, _, ..])
            {
                throw new ArgumentException($"'{extension}' is not a file extension with a leading dot.", nameof(extensions));
            }

            openers[extension] = open;
        }

        return new AudioFileFormats(openers);
    }

    /// <summary>Opens <paramref name="file"/> in the format of its extension. An extension without a format throws
    /// <see cref="NotSupportedException"/>; <see cref="Supports"/> tells in advance.</summary>
    public ISdtsContainer Open(FileInfo file)
    {
        ArgumentNullException.ThrowIfNull(file);

        return _openers.TryGetValue(file.Extension, out Func<FileInfo, ISdtsContainer>? open)
            ? open(file)
            : throw new NotSupportedException($"'{file.FullName}' has no supported audio file extension.");
    }

    /// <summary>Opens <paramref name="file"/> as the record type of the caller, for example a class derived from
    /// <see cref="SdtsFile"/>. The record owns the container; when <paramref name="wrap"/> throws, the container is
    /// closed.</summary>
    public TRecord Open<TRecord>(FileInfo file, Func<ISdtsContainer, TRecord> wrap)
        where TRecord : notnull
    {
        ArgumentNullException.ThrowIfNull(wrap);

        ISdtsContainer container = Open(file);
        try
        {
            return wrap(container);
        }
        catch
        {
            container.Dispose();
            throw;
        }
    }

    /// <summary>Opens <paramref name="file"/> as the record type of the caller, applies <paramref name="mutate"/>, saves
    /// the container and closes it and the record. Nothing is saved when <paramref name="mutate"/> throws.</summary>
    public void Edit<TRecord>(FileInfo file, Func<ISdtsContainer, TRecord> wrap, Action<TRecord> mutate)
        where TRecord : notnull
    {
        ArgumentNullException.ThrowIfNull(wrap);
        ArgumentNullException.ThrowIfNull(mutate);

        using ISdtsContainer container = Open(file);
        TRecord record = wrap(container);
        using var ownedRecord = record as IDisposable;
        mutate(record);
        container.Save();
    }
}
