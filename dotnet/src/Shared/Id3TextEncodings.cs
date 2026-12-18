using TagLib;

namespace SocialDanceTaggingStandard.Shared;

/// <summary>The SDTS rule for the encoding of an ID3v2 frame that is written: a frame keeps its encoding when the new
/// text fits it, and is widened to UTF-8 when it does not. Only Latin-1 cannot hold every character.</summary>
internal static class Id3TextEncodings
{
    private const char Latin1Last = 'ÿ';

    /// <summary>The encoding a frame stored as <paramref name="current"/> gets for <paramref name="texts"/>.</summary>
    internal static StringType For(StringType current, params IEnumerable<string?> texts) =>
        current == StringType.Latin1 && !texts.All(FitsLatin1) ? StringType.UTF8 : current;

    private static bool FitsLatin1(string? text) => text is null || text.All(character => character <= Latin1Last);
}
