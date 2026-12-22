namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>
/// Where a file keeps its Vorbis comment header: the comment block of a FLAC file or the second packet of an Ogg stream.
/// A header here is the signature that the format puts in front of the comments, followed by the comments.
/// </summary>
internal abstract class VorbisCommentHeader
{
    /// <summary>The signature of a header that is not stored yet; null when the format cannot know it before it is
    /// read.</summary>
    internal abstract byte[]? NewSignature { get; }

    /// <summary>True when TagLib renders the header with a closing framing bit.</summary>
    internal abstract bool HasFramingBit { get; }

    /// <summary>The header as stored; null when the file has none or it cannot be found.</summary>
    internal abstract byte[]? Read(FileStream stream);

    /// <summary>The length of the signature in front of the comments of <paramref name="header"/>; null for a codec
    /// whose header this class does not know.</summary>
    internal abstract int? SignatureLength(ReadOnlySpan<byte> header);

    /// <summary>Writes <paramref name="replacement"/> over the stored header when that header is
    /// <paramref name="expected"/> and has its length; false, with nothing written, otherwise.</summary>
    internal abstract bool TryOverwrite(FileStream stream, ReadOnlySpan<byte> expected, ReadOnlySpan<byte> replacement);
}
