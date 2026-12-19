using System.Collections.Immutable;
using System.Globalization;
using SocialDanceTaggingStandard.Containers;
using TagLib;
using TagLib.Id3v2;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Shared;

/// <summary>The frames of an ID3v2 tag as raw entries, in tag order with duplicates kept: the raw view of an ID3 file
/// and of the ID3 tag a FLAC, WAV or AIFF file carries.</summary>
internal static class Id3RawFrames
{
    private const byte RenderVersion = 4;
    private const byte LastEncoding = (byte)StringType.UTF8;

    internal static ImmutableArray<RawTagEntry> Read(Id3v2Tag tag) => [.. tag.GetFrames().Select(frame => Entry(frame, tag.Version))];

    private static RawTagEntry Entry(Frame frame, byte tagVersion)
    {
        string id = frame.FrameId.ToString();
        return frame switch
        {
            UserTextInformationFrame text => Text(SourceKey.Id3Frame(id, text.Description ?? ""), text.Text, TagRegion.UserText),
            TextInformationFrame text => Text(SourceKey.Id3Frame(id), text.Text, TagRegion.None),
            CommentsFrame comment => Text(Described(id, comment.Description), [comment.Text ?? ""], TagRegion.Comments),
            UnsynchronisedLyricsFrame lyrics => Text(Described(id, lyrics.Description), [lyrics.Text ?? ""], TagRegion.None),
            UserUrlLinkFrame => UserUrl(id, UnparsedBody(frame, tagVersion)),
            UrlLinkFrame => Url(id, UnparsedBody(frame, tagVersion)),
            PopularimeterFrame popm => Text(
                SourceKey.Id3Frame(id, popm.User ?? ""), [popm.Rating.ToString(CultureInfo.InvariantCulture)], TagRegion.None),
            PrivateFrame owned => Binary(SourceKey.Id3Frame(id, owned.Owner ?? ""), owned.PrivateData),
            UniqueFileIdentifierFrame owned => Binary(SourceKey.Id3Frame(id, owned.Owner ?? ""), owned.Identifier),
            AttachmentFrame attachment => Binary(Described(id, attachment.Description), attachment.Data),
            UnknownFrame unknown => Binary(SourceKey.Id3Frame(id), unknown.Data),
            _ => Binary(SourceKey.Id3Frame(id), UnparsedBody(frame, RenderVersion)),
        };
    }

    /// <summary>The body of <paramref name="frame"/> as TagLib# holds it. A URL frame rendered in the version it was
    /// read in returns its stored bytes without parsing them; reading its properties would parse them, and TagLib# 2.3.0
    /// loses the fields of a <c>WXXX</c> frame it parses, also on the next save.</summary>
    private static ByteVector UnparsedBody(Frame frame, byte version) =>
        frame.Render(version).Mid((int)FrameHeader.Size(version));

    /// <summary>A <c>WXXX</c> body: encoding byte, description ending in a terminator of that encoding, Latin-1 URL.</summary>
    private static RawTagEntry UserUrl(string id, ByteVector body)
    {
        if (body.Count == 0)
        {
            return new(SourceKey.Id3Frame(id, ""), [], body.Data, TagRegion.None);
        }

        StringType encoding = body[0] <= LastEncoding ? (StringType)body[0] : StringType.Latin1;
        int terminatorLength = encoding is StringType.UTF16 or StringType.UTF16BE ? 2 : 1;
        int end = TerminatorAt(body, 1, terminatorLength);
        string description = body.ToString(encoding, 1, end - 1).TrimEnd('\0');
        int urlStart = Math.Min(end + terminatorLength, body.Count);
        string url = body.ToString(StringType.Latin1, urlStart, body.Count - urlStart).TrimEnd('\0');
        return new(SourceKey.Id3Frame(id, description), [url], body.Data, TagRegion.None);
    }

    private static RawTagEntry Url(string id, ByteVector body) =>
        new(SourceKey.Id3Frame(id), [body.ToString(StringType.Latin1).TrimEnd('\0')], null, TagRegion.None);

    /// <summary>The offset of the first terminator at or after <paramref name="start"/>, aligned to the code unit of a
    /// two-byte encoding; the body length when there is none.</summary>
    private static int TerminatorAt(ByteVector body, int start, int length)
    {
        for (int offset = start; offset + length <= body.Count; offset += length)
        {
            if (body[offset] == 0 && (length == 1 || body[offset + 1] == 0))
            {
                return offset;
            }
        }

        return body.Count;
    }

    private static SourceKey Described(string id, string? description) =>
        string.IsNullOrEmpty(description) ? SourceKey.Id3Frame(id) : SourceKey.Id3Frame(id, description);

    private static RawTagEntry Text(SourceKey key, IEnumerable<string>? values, TagRegion region) =>
        new(key, [.. values ?? []], null, region);

    private static RawTagEntry Binary(SourceKey key, ByteVector? data) =>
        new(key, [], data?.Data ?? [], TagRegion.None);
}
