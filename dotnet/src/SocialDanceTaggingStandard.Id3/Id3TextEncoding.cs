namespace SocialDanceTaggingStandard.Id3;

/// <summary>The text encoding byte of an ID3v2 frame. A frame that SDTS writes keeps its encoding when the new text fits
/// it and becomes <see cref="Utf8"/> when it does not; a new frame is <see cref="Utf8"/>.</summary>
public enum Id3TextEncoding
{
    /// <summary>ISO-8859-1: holds only the characters up to U+00FF.</summary>
    Latin1 = 0,

    /// <summary>UTF-16 with a byte order mark.</summary>
    Utf16 = 1,

    /// <summary>UTF-16 big endian without a byte order mark (ID3v2.4 only).</summary>
    Utf16BigEndian = 2,

    /// <summary>UTF-8 (ID3v2.4 only).</summary>
    Utf8 = 3,
}
