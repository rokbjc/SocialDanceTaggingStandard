using System.Collections.Frozen;
using TagLib;
using TagLib.Id3v2;
using File = TagLib.File;
using Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Id3;

/// <summary>Reads the text of an ID3v2.2 or ID3v2.3 tag without the losses of TagLib#.</summary>
public static class LegacyId3TextExtensions
{
    private const byte Id3v24 = 4;
    private const string UserText = "TXXX";
    private const string InvolvedPeople23 = "IPLS";

    // TagLib builds one date from these frames while it parses the tag.
    private static readonly FrozenSet<string> DateFrames =
        new[] { "TDRC", "TDAT", "TIME" }.ToFrozenSet(StringComparer.Ordinal);

    extension(File file)
    {
        /// <summary>
        /// Restores the text that TagLib# 2.3.0 changes when it reads an ID3v2.2 or ID3v2.3 tag at the start of the
        /// file: it splits names at <c>/</c> (<c>AC/DC</c>) and drops everything after the first NUL, which removes the
        /// names from <c>IPLS</c>. The credits of <c>IPLS</c> move to <c>TIPL</c>, and the next save writes ID3v2.4.
        /// Call it right after opening the file, before any change. A file with an ID3v2.4 tag or none stays as it is.
        /// </summary>
        public void RestoreLegacyId3Text()
        {
            ArgumentNullException.ThrowIfNull(file);

            if (file.GetTag(TagTypes.Id3v2, create: false) is not Tag tag || ReadTagAtStart(file) is not var (header, data))
            {
                return;
            }

            foreach (IGrouping<string, ByteVector> stored in ReadTextFrames(header, data).GroupBy(frame => frame.Id, frame => frame.Body, StringComparer.Ordinal))
            {
                TextInformationFrame[] parsed = [.. tag.GetFrames<TextInformationFrame>(stored.Key)];
                ByteVector[] bodies = [.. stored];
                if (parsed.Length == bodies.Length)
                {
                    foreach ((TextInformationFrame frame, ByteVector body) in parsed.Zip(bodies))
                    {
                        Restore(frame, stored.Key, body);
                    }
                }
            }

            MoveInvolvedPeople(tag);
            tag.Version = Id3v24;
        }
    }

    private static (Header Header, ByteVector Data)? ReadTagAtStart(File file)
    {
        File.AccessMode mode = file.Mode;
        file.Mode = File.AccessMode.Read;
        try
        {
            file.Seek(0);
            ByteVector start = file.ReadBlock((int)Header.Size);
            if (start.Count < Header.Size || !start.StartsWith(Header.FileIdentifier))
            {
                return null;
            }

            var header = new Header(start);
            return header.MajorVersion < Id3v24 ? (header, file.ReadBlock((int)header.TagSize)) : null;
        }
        finally
        {
            file.Mode = mode;
        }
    }

    private static IEnumerable<(string Id, ByteVector Body)> ReadTextFrames(Header header, ByteVector data)
    {
        if (header.Flags.HasFlag(HeaderFlags.Unsynchronisation))
        {
            SynchData.ResynchByteVector(data);
        }

        int headerSize = (int)FrameHeader.Size(header.MajorVersion);
        int offset = header.Flags.HasFlag(HeaderFlags.ExtendedHeader)
            ? (int)new ExtendedHeader(data, header.MajorVersion).Size
            : 0;

        while (offset >= 0 && offset < data.Count - headerSize && data[offset] != 0)
        {
            var frame = new FrameHeader(data.Mid(offset, headerSize), header.MajorVersion);
            int bodyOffset = offset + headerSize;
            int size = (int)Math.Min(frame.FrameSize, (uint)(data.Count - bodyOffset));
            offset = bodyOffset + size;

            bool isPlain = (frame.Flags & (FrameFlags.Compression | FrameFlags.Encryption | FrameFlags.GroupingIdentity)) == FrameFlags.None;
            if (isPlain && size > 0 && frame.FrameId?.ToString(StringType.Latin1) is { } id && IsRestorable(id))
            {
                yield return (id, data.Mid(bodyOffset, size));
            }
        }
    }

    private static bool IsRestorable(string id) =>
        id == InvolvedPeople23 || (id.StartsWith('T') && id != UserText && !DateFrames.Contains(id));

    private static void Restore(TextInformationFrame frame, string id, ByteVector body)
    {
        var encoding = (StringType)body[0];
        if (!Enum.IsDefined(encoding))
        {
            return;
        }

        string[] stored = [.. body.ToStrings(encoding, 1)];
        int length = Array.FindLastIndex(stored, value => value.Length > 0) + 1;
        string[] text = stored[..length];
        if (id == Id3Frames.TCON.Value)
        {
            // "(17)" refers to an ID3v1 genre, which TagLib resolves.
            if (text.Any(value => value.StartsWith('(')))
            {
                return;
            }

            text = [.. text.SelectMany(value => value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))];
        }

        if (!text.SequenceEqual(frame.Text, StringComparer.Ordinal))
        {
            frame.TextEncoding = StringType.UTF8;
            frame.Text = text;
        }
    }

    private static void MoveInvolvedPeople(Tag tag)
    {
        if (tag.GetFrames<TextInformationFrame>(InvolvedPeople23).FirstOrDefault() is not { } old
            || tag.GetFrames(Id3Frames.TIPL.Value).Any())
        {
            return;
        }

        tag.AddFrame(new TextInformationFrame(Id3Frames.TIPL.Value, StringType.UTF8) { Text = old.Text });
        tag.RemoveFrame(old);
    }
}
