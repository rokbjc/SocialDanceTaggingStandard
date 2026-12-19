using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.ExceptionServices;
using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Mp4;
using SocialDanceTaggingStandard.Vorbis;

namespace SocialDanceTaggingStandard.Files;

/// <summary>
/// The file formats a program can open, keyed by file extension. An instance never changes: <see cref="With(IEnumerable{string}, AudioFileFormat)"/>
/// returns a copy, so a consumer with its own formats keeps its own instance and does not affect other users of the
/// library.
/// </summary>
public sealed class AudioFileFormats
{
    private const char ExtensionStart = '.';

    private static readonly TimeSpan MaxParseBudget = TimeSpan.FromMilliseconds(int.MaxValue);

    private readonly FrozenDictionary<string, AudioFileFormat> _formats;

    private AudioFileFormats(IEnumerable<KeyValuePair<string, AudioFileFormat>> formats) =>
        _formats = formats.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    /// <summary>MP3, MP4 (<c>.m4a</c>, <c>.m4b</c>, <c>.mp4</c>), Ogg (<c>.opus</c>, <c>.ogg</c>) and FLAC, and WAV
    /// (<c>.wav</c>) and AIFF (<c>.aif</c>, <c>.aiff</c>) read only.</summary>
    public static AudioFileFormats Default { get; } = new AudioFileFormats([])
        .With([".mp3"], AudioFileFormat.ReadWrite(file => new Id3File(file), Id3File.OpenTagsOnly))
        .With([".m4a", ".m4b", ".mp4"], AudioFileFormat.ReadWrite(file => new Mp4File(file), Mp4File.OpenTagsOnly))
        .With([".opus", ".ogg"], AudioFileFormat.ReadWrite(file => new OggFile(file), OggFile.OpenTagsOnly))
        .With([".flac"], AudioFileFormat.ReadWrite(file => new FlacFile(file), FlacFile.OpenTagsOnly))
        .With([".wav"], AudioFileFormat.ReadOnly(file => new WavFile(file), WavFile.OpenTagsOnly))
        .With([".aif", ".aiff"], AudioFileFormat.ReadOnly(file => new AiffFile(file), AiffFile.OpenTagsOnly));

    /// <summary>The extensions with the leading dot, in no particular order.</summary>
    public IReadOnlyCollection<string> Extensions => _formats.Keys;

    /// <summary>Whether the extension of <paramref name="file"/> has a format. The file is not read.</summary>
    public bool Supports(FileInfo file)
    {
        ArgumentNullException.ThrowIfNull(file);
        return _formats.ContainsKey(file.Extension);
    }

    /// <summary>The format of the extension of <paramref name="file"/>, compared without regard to case; false when it
    /// has none. The file is not read.</summary>
    public bool TryGet(FileInfo file, [NotNullWhen(true)] out AudioFileFormat? format)
    {
        ArgumentNullException.ThrowIfNull(file);
        return _formats.TryGetValue(file.Extension, out format);
    }

    /// <summary>A copy in which <paramref name="open"/> opens <paramref name="extensions"/> as a format that can save,
    /// also where this instance already has a format for one of them.</summary>
    /// <param name="extensions">File extensions with the leading dot, for example <c>.aiff</c>.</param>
    /// <param name="open">Opens a file. The caller of <see cref="Open(FileInfo)"/> owns the returned container.</param>
    public AudioFileFormats With(IEnumerable<string> extensions, Func<FileInfo, ISdtsContainer> open) =>
        With(extensions, AudioFileFormat.ReadWrite(open));

    /// <summary>A copy in which <paramref name="format"/> opens <paramref name="extensions"/>, also where this instance
    /// already has a format for one of them.</summary>
    /// <param name="extensions">File extensions with the leading dot, for example <c>.aiff</c>.</param>
    /// <param name="format">The format of the files with those extensions.</param>
    public AudioFileFormats With(IEnumerable<string> extensions, AudioFileFormat format)
    {
        ArgumentNullException.ThrowIfNull(extensions);
        ArgumentNullException.ThrowIfNull(format);

        var formats = new Dictionary<string, AudioFileFormat>(_formats, StringComparer.OrdinalIgnoreCase);
        foreach (string extension in extensions)
        {
            if (extension is not [ExtensionStart, _, ..])
            {
                throw new ArgumentException($"'{extension}' is not a file extension with a leading dot.", nameof(extensions));
            }

            formats[extension] = format;
        }

        return new AudioFileFormats(formats);
    }

    /// <summary>Opens <paramref name="file"/> in the format of its extension. An extension without a format throws
    /// <see cref="NotSupportedException"/>; <see cref="Supports"/> tells in advance.</summary>
    public ISdtsContainer Open(FileInfo file)
    {
        ArgumentNullException.ThrowIfNull(file);
        return FormatOf(file).Open(file);
    }

    /// <summary>Opens <paramref name="file"/> for its tags with <see cref="AudioFileFormat.OpenTagsOnly"/> of the format of
    /// its extension. An extension without a format throws <see cref="NotSupportedException"/>.</summary>
    public ISdtsContainer OpenTagsOnly(FileInfo file)
    {
        ArgumentNullException.ThrowIfNull(file);
        return FormatOf(file).OpenTagsOnly(file);
    }

    /// <summary>Opens <paramref name="file"/> like <see cref="Open(FileInfo)"/>, but reports an unsupported, missing,
    /// damaged or too slow file as a case of the result instead of an exception. A locked or denied file still throws its
    /// <see cref="IOException"/> or <see cref="UnauthorizedAccessException"/>, because a later retry can succeed. The parse
    /// runs on its own thread and the result is <see cref="AudioOpenResult.TimedOut"/> when it takes longer than
    /// <paramref name="parseBudget"/>; <see cref="Timeout.InfiniteTimeSpan"/> parses on the calling thread without a
    /// bound.</summary>
    public AudioOpenResult Load(FileInfo file, TimeSpan parseBudget)
    {
        ArgumentNullException.ThrowIfNull(file);
        return OpenWithin(file, parseBudget, static (format, opened) => format.Open(opened));
    }

    /// <summary>Opens <paramref name="file"/> like <see cref="OpenTagsOnly(FileInfo)"/>, with the outcomes and the
    /// <paramref name="parseBudget"/> of <see cref="Load"/>.</summary>
    public AudioOpenResult LoadTagsOnly(FileInfo file, TimeSpan parseBudget)
    {
        ArgumentNullException.ThrowIfNull(file);
        return OpenWithin(file, parseBudget, static (format, opened) => format.OpenTagsOnly(opened));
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
    /// the container and closes it and the record. Nothing is saved when <paramref name="mutate"/> throws. A format that
    /// is <see cref="AudioFileFormat.IsReadOnly"/> throws <see cref="NotSupportedException"/> before the file is
    /// opened.</summary>
    public void Edit<TRecord>(FileInfo file, Func<ISdtsContainer, TRecord> wrap, Action<TRecord> mutate)
        where TRecord : notnull
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(wrap);
        ArgumentNullException.ThrowIfNull(mutate);

        AudioFileFormat format = FormatOf(file);
        if (format.IsReadOnly)
        {
            throw new NotSupportedException($"'{file.FullName}' is in a format whose tags SDTS reads only; it was not opened.");
        }

        using ISdtsContainer container = format.Open(file);
        TRecord record = wrap(container);
        using var ownedRecord = record as IDisposable;
        mutate(record);
        container.Save();
    }

    private AudioFileFormat FormatOf(FileInfo file) =>
        _formats.TryGetValue(file.Extension, out AudioFileFormat? format)
            ? format
            : throw new NotSupportedException($"'{file.FullName}' has no supported audio file extension.");

    private AudioOpenResult OpenWithin(FileInfo file, TimeSpan parseBudget, Func<AudioFileFormat, FileInfo, ISdtsContainer> open)
    {
        if (parseBudget != Timeout.InfiniteTimeSpan)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(parseBudget, TimeSpan.Zero);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(parseBudget, MaxParseBudget);
        }

        if (!_formats.TryGetValue(file.Extension, out AudioFileFormat? format))
        {
            return new AudioOpenResult.Unsupported(file);
        }

        if (parseBudget == Timeout.InfiniteTimeSpan)
        {
            return Classify(file, () => open(format, file));
        }

        var attempt = new ParseAttempt(() => open(format, file));
        var parse = new Thread(attempt.Run) { IsBackground = true, Name = $"SDTS parse of {file.Name}" };
        parse.Start();
        if (!parse.Join(parseBudget) && attempt.TryAbandon(out Task<Exception?>? abandoned))
        {
            return new AudioOpenResult.TimedOut(file, parseBudget, abandoned);
        }

        return Classify(file, attempt.Result);
    }

    private static AudioOpenResult Classify(FileInfo file, Func<ISdtsContainer> open)
    {
        try
        {
            return new AudioOpenResult.Opened(open());
        }
        catch (SdtsUnreadableFileException exception)
        {
            return new AudioOpenResult.Damaged(file, exception);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            return new AudioOpenResult.Missing(file);
        }
    }

    /// <summary>One parse on its own thread. Once abandoned, the parse disposes what it opened and reports its end through
    /// the task of <see cref="TryAbandon"/>.</summary>
    private sealed class ParseAttempt(Func<ISdtsContainer> open)
    {
        private readonly object _gate = new();
        private readonly TaskCompletionSource<Exception?> _abandoned = new(TaskCreationOptions.RunContinuationsAsynchronously);

        // guarded by _gate
        private bool _isFinished;
        private bool _isAbandoned;
        private ISdtsContainer? _container;
        private ExceptionDispatchInfo? _fault;

        internal void Run()
        {
            ISdtsContainer? container = null;
            Exception? fault = null;
            try
            {
                container = open();
            }
#pragma warning disable CA1031 // Thread root: every fault goes to the waiting caller or to the task of an abandoned parse.
            catch (Exception exception)
#pragma warning restore CA1031
            {
                fault = exception;
            }

            lock (_gate)
            {
                _isFinished = true;
                if (!_isAbandoned)
                {
                    _container = container;
                    _fault = fault is null ? null : ExceptionDispatchInfo.Capture(fault);
                    return;
                }
            }

            container?.Dispose();
            _abandoned.SetResult(fault);
        }

        /// <summary>False when the parse has already ended, so its result counts; else marks it abandoned and gives the
        /// task that completes when it ends.</summary>
        internal bool TryAbandon([NotNullWhen(true)] out Task<Exception?>? abandoned)
        {
            lock (_gate)
            {
                if (_isFinished)
                {
                    abandoned = null;
                    return false;
                }

                _isAbandoned = true;
                abandoned = _abandoned.Task;
                return true;
            }
        }

        /// <summary>The container of an ended parse, or its exception rethrown with the original stack.</summary>
        internal ISdtsContainer Result()
        {
            lock (_gate)
            {
                _fault?.Throw();
                return _container ?? throw new InvalidOperationException("The parse ended without a container or an exception.");
            }
        }
    }
}
