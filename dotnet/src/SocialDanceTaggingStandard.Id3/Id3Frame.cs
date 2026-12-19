using SocialDanceTaggingStandard.Containers;
using TagLib;
using TagLib.Id3v2;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Id3;

/// <summary>
/// One frame of an <see cref="Id3Tag"/>: a live view that reads the frame's current values. It is changed only through
/// the <see cref="Id3Tag"/> it came from, and becomes stale once that tag no longer holds the frame.
/// </summary>
public abstract class Id3Frame
{
    private protected Id3Frame(Id3v2Tag tag, Frame frame)
    {
        Tag = tag;
        Inner = frame;
        Id = new Id3FrameId(frame.FrameId.ToString(StringType.Latin1));
    }

    /// <summary>The 4-character id of the frame.</summary>
    public Id3FrameId Id { get; }

    internal Id3v2Tag Tag { get; }

    internal Frame Inner { get; }

    internal static Id3Frame Of(Id3v2Tag tag, Frame frame) => frame switch
    {
        UserTextInformationFrame userText => new Id3UserTextFrame(tag, userText),
        TextInformationFrame text => new Id3TextFrame(tag, text),
        CommentsFrame comment => new Id3CommentFrame(tag, comment),
        UnsynchronisedLyricsFrame lyrics => new Id3LyricsFrame(tag, lyrics),
        PrivateFrame data => new Id3PrivateFrame(tag, data),
        PopularimeterFrame popularimeter => new Id3PopularimeterFrame(tag, popularimeter),
        _ => new Id3OtherFrame(tag, frame),
    };

    private protected static Id3TextEncoding EncodingOf(StringType encoding) => encoding switch
    {
        StringType.Latin1 => Id3TextEncoding.Latin1,
        StringType.UTF16 or StringType.UTF16LE => Id3TextEncoding.Utf16,
        StringType.UTF16BE => Id3TextEncoding.Utf16BigEndian,
        StringType.UTF8 => Id3TextEncoding.Utf8,
        _ => throw new InvalidDataException($"TagLib reported the text encoding {encoding}, which ID3v2 does not define."),
    };
}

/// <summary>A text information frame (<c>T***</c> except <c>TXXX</c>), <c>TIPL</c> and <c>TMCL</c> included.</summary>
public sealed class Id3TextFrame : Id3Frame
{
    private readonly TextInformationFrame _frame;

    internal Id3TextFrame(Id3v2Tag tag, TextInformationFrame frame)
        : base(tag, frame) => _frame = frame;

    /// <summary>Every text value of the frame as stored, empty ones included.</summary>
    public IReadOnlyList<string> Values => [.. _frame.Text];

    /// <summary>The encoding the frame is written in.</summary>
    public Id3TextEncoding Encoding => EncodingOf(_frame.TextEncoding);
}

/// <summary>A user text frame (<c>TXXX</c>).</summary>
public sealed class Id3UserTextFrame : Id3Frame
{
    private readonly UserTextInformationFrame _frame;

    internal Id3UserTextFrame(Id3v2Tag tag, UserTextInformationFrame frame)
        : base(tag, frame) => _frame = frame;

    /// <summary>The description; empty when the frame has none.</summary>
    public Id3UserTextDescription Description => new(_frame.Description ?? "");

    /// <summary>Every text value of the frame as stored, empty ones included.</summary>
    public IReadOnlyList<string> Values => [.. _frame.Text];

    /// <summary>The encoding the frame is written in.</summary>
    public Id3TextEncoding Encoding => EncodingOf(_frame.TextEncoding);
}

/// <summary>A comment frame (<c>COMM</c>).</summary>
public sealed class Id3CommentFrame : Id3Frame
{
    private readonly CommentsFrame _frame;

    internal Id3CommentFrame(Id3v2Tag tag, CommentsFrame frame)
        : base(tag, frame) => _frame = frame;

    internal CommentsFrame Comment => _frame;

    /// <summary>The description; empty for the canonical comment.</summary>
    public Id3CommentDescription Description => new(_frame.Description ?? "");

    /// <summary>The three characters of the language code as stored.</summary>
    public Id3Language Language => new(_frame.Language ?? "");

    /// <summary>The text; empty when the frame has none.</summary>
    public string Text => _frame.Text ?? "";

    /// <summary>The encoding the frame is written in.</summary>
    public Id3TextEncoding Encoding => EncodingOf(_frame.TextEncoding);
}

/// <summary>An unsynchronised lyrics frame (<c>USLT</c>).</summary>
public sealed class Id3LyricsFrame : Id3Frame
{
    private readonly UnsynchronisedLyricsFrame _frame;

    internal Id3LyricsFrame(Id3v2Tag tag, UnsynchronisedLyricsFrame frame)
        : base(tag, frame) => _frame = frame;

    /// <summary>The content descriptor; empty when the frame has none.</summary>
    public string Description => _frame.Description ?? "";

    /// <summary>The three characters of the language code as stored.</summary>
    public Id3Language Language => new(_frame.Language ?? "");

    /// <summary>The lyrics; empty when the frame has none.</summary>
    public string Text => _frame.Text ?? "";

    /// <summary>The encoding the frame is written in.</summary>
    public Id3TextEncoding Encoding => EncodingOf(_frame.TextEncoding);
}

/// <summary>A private frame (<c>PRIV</c>).</summary>
public sealed class Id3PrivateFrame : Id3Frame
{
    private readonly PrivateFrame _frame;

    internal Id3PrivateFrame(Id3v2Tag tag, PrivateFrame frame)
        : base(tag, frame) => _frame = frame;

    /// <summary>The owner identifier; empty for a stored frame without data, whose owner TagLib# 2.3.0 does not read.</summary>
    public Id3PrivateOwner Owner => new(_frame.Owner ?? "");

    /// <summary>A copy of the private data; empty when the frame holds only its owner.</summary>
    public ReadOnlyMemory<byte> Data => _frame.PrivateData?.Data is { } data ? data.ToArray() : ReadOnlyMemory<byte>.Empty;
}

/// <summary>A popularimeter frame (<c>POPM</c>).</summary>
public sealed class Id3PopularimeterFrame : Id3Frame
{
    private readonly PopularimeterFrame _frame;

    internal Id3PopularimeterFrame(Id3v2Tag tag, PopularimeterFrame frame)
        : base(tag, frame) => _frame = frame;

    internal PopularimeterFrame Popularimeter => _frame;

    /// <summary>The owner, usually an e-mail address.</summary>
    public PopmOwner Owner => new(_frame.User ?? "");

    /// <summary>The rating byte: 0 is unknown, 1 the worst and 255 the best.</summary>
    public byte Rating => _frame.Rating;

    /// <summary>The play counter.</summary>
    public ulong PlayCount => _frame.PlayCount;
}

/// <summary>Any other frame (<c>APIC</c>, <c>UFID</c>, <c>W***</c>, a frame TagLib does not know): it can be copied and
/// removed.</summary>
public sealed class Id3OtherFrame : Id3Frame
{
    internal Id3OtherFrame(Id3v2Tag tag, Frame frame)
        : base(tag, frame)
    {
    }
}
