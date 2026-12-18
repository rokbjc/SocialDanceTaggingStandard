using System.Collections.Frozen;
using System.Globalization;
using TagLib;
using TagLib.Id3v2;
using File = TagLib.File;
using Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Id3;

/// <summary>Reads an ID3v2.2 or ID3v2.3 tag without the losses of TagLib#.</summary>
public static class LegacyId3TextExtensions
{
    private const byte Id3v22 = 2;
    private const byte Id3v24 = 4;
    private const int FrameIdLength = 4;
    private const string UserText = "TXXX";
    private const string UserLink = "WXXX";
    private const string InvolvedPeople23 = "IPLS";
    private const string Grouping22 = "GP1";
    private const string Grouping = "GRP1";
    private const string DayAndMonth = "TDAT";
    private const string Time = "TIME";

    // Some tools, TagLib among them, write the month first.
    private static readonly string[] DayAndMonthFormats = ["yyyyddMM", "yyyyMMdd"];

    private static readonly FrozenSet<string> DateFrames =
        new[] { Id3Frames.TDRC.Value, DayAndMonth, Time }.ToFrozenSet(StringComparer.Ordinal);

    // TagLib maps TXT to TOLY, the original lyricist, and does not know the sort fields of iTunes.
    private static readonly FrozenDictionary<string, string> CorrectedIds = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["TXT"] = "TEXT",
        ["TSA"] = "TSOA",
        ["TSC"] = "TSOC",
        ["TSP"] = "TSOP",
        ["TST"] = "TSOT",
        ["TS2"] = "TSO2",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    extension(File file)
    {
        /// <summary>
        /// Restores what TagLib# 2.3.0 changes when it reads an ID3v2.2 or ID3v2.3 tag at the start of the file: names
        /// split at <c>/</c> (<c>AC/DC</c>), text dropped after the first NUL (the names in <c>IPLS</c>), swapped day and
        /// month, and the links in <c>WXXX</c>. The credits of <c>IPLS</c> move to <c>TIPL</c>, frames without an ID3v2.4
        /// id are removed, and the next save writes ID3v2.4. Call it right after opening the file, before any change. A
        /// file with an ID3v2.4 tag or none stays as it is.
        /// </summary>
        public void RestoreLegacyId3Text()
        {
            ArgumentNullException.ThrowIfNull(file);

            if (file.GetTag(TagTypes.Id3v2, create: false) is not Tag tag
                || Id3TagSave.ReadTagAtStart(file, header => header.MajorVersion < Id3v24) is not var (header, data))
            {
                return;
            }

            Restore(tag, header, data);

            if (!file.TagTypesOnDisk.HasFlag(TagTypes.Id3v1) && file.GetTag(TagTypes.Id3v1, create: false) is { } added)
            {
                added.Performers = tag.Performers;
            }
        }
    }

    /// <summary>Applies <c>RestoreLegacyId3Text</c> to <paramref name="tag"/>, parsed by TagLib from
    /// <paramref name="tagBytes"/>, which hold a whole ID3v2 tag from its header on, as an ID3 chunk of a WAV or AIFF
    /// file does.</summary>
    internal static void RestoreLegacyText(Tag tag, ByteVector tagBytes)
    {
        if (tagBytes.Count < Header.Size || !tagBytes.StartsWith(Header.FileIdentifier))
        {
            return;
        }

        var header = new Header(tagBytes.Mid(0, (int)Header.Size));
        if (header.MajorVersion < Id3v24)
        {
            int bodyBytes = (int)Math.Min(header.TagSize, (uint)(tagBytes.Count - (int)Header.Size));
            Restore(tag, header, tagBytes.Mid((int)Header.Size, bodyBytes));
        }
    }

    private static void Restore(Tag tag, Header header, ByteVector data)
    {
        StoredFrame[] stored = [.. ReadFrames(header, data)];
        foreach (IGrouping<string, StoredFrame> sameId in stored.GroupBy(frame => frame.Id, StringComparer.Ordinal))
        {
            Frame[] parsed = [.. tag.GetFrames().Where(frame => IdOf(frame) == sameId.Key)];
            StoredFrame[] originals = [.. sameId];
            if (parsed.Length == originals.Length)
            {
                foreach ((Frame frame, StoredFrame original) in parsed.Zip(originals))
                {
                    Restore(tag, frame, original);
                }
            }
        }

        RestoreDate(tag, stored);
        MoveInvolvedPeople(tag);
        foreach (Frame frame in tag.GetFrames().Where(frame => frame.FrameId.Count != FrameIdLength).ToArray())
        {
            tag.RemoveFrame(frame);
        }

        tag.Version = Id3v24;

        // With this flag TagLib changes the stored bytes of a frame again on every save.
        tag.Flags &= ~HeaderFlags.Unsynchronisation;
    }

    private static string IdOf(Frame frame) => frame.FrameId.ToString(StringType.Latin1);

    private static IEnumerable<StoredFrame> ReadFrames(Header header, ByteVector data)
    {
        if (header.Flags.HasFlag(HeaderFlags.Unsynchronisation))
        {
            SynchData.ResynchByteVector(data);
        }

        int headerSize = (int)FrameHeader.Size(header.MajorVersion);
        int idLength = header.MajorVersion == Id3v22 ? 3 : FrameIdLength;
        int offset = header.Flags.HasFlag(HeaderFlags.ExtendedHeader)
            ? (int)new ExtendedHeader(data, header.MajorVersion).Size
            : 0;

        while (offset >= 0 && offset < data.Count - headerSize && data[offset] != 0)
        {
            string storedId = data.Mid(offset, idLength).ToString(StringType.Latin1);
            var frame = new FrameHeader(data.Mid(offset, headerSize), header.MajorVersion);
            int bodyOffset = offset + headerSize;
            int size = (int)Math.Min(frame.FrameSize, (uint)(data.Count - bodyOffset));
            offset = bodyOffset + size;

            bool isPlain = (frame.Flags & (FrameFlags.Compression | FrameFlags.Encryption | FrameFlags.GroupingIdentity)) == FrameFlags.None;
            if (isPlain && size > 0 && frame.FrameId?.ToString(StringType.Latin1) is { } id)
            {
                yield return new StoredFrame(storedId, id, data.Mid(bodyOffset, size));
            }
        }
    }

    private static void Restore(Tag tag, Frame frame, StoredFrame stored)
    {
        if (stored.Id == UserLink)
        {
            // The body has the same layout in ID3v2.4, and TagLib writes an unparsed body of that version unchanged.
            ByteVector link = [.. ByteVector.FromString(UserLink, StringType.Latin1), .. SynchData.FromUInt((uint)stored.Body.Count), 0, 0, .. stored.Body];
            tag.RemoveFrame(frame);
            tag.AddFrame(new UserUrlLinkFrame(link, Id3v24));
            return;
        }

        if (stored.StoredId == Grouping22)
        {
            tag.RemoveFrame(frame);
            tag.AddFrame(new UnknownFrame(Grouping, stored.Body));
            return;
        }

        bool hasText = stored.Id == InvolvedPeople23
            || (stored.Id.StartsWith('T') && stored.Id != UserText && !DateFrames.Contains(stored.Id));
        if (!hasText || frame is not TextInformationFrame parsed || TextOf(stored, parsed) is not { } text)
        {
            return;
        }

        if (CorrectedIds.TryGetValue(stored.StoredId, out string? id))
        {
            tag.RemoveFrame(frame);
            tag.AddFrame(new TextInformationFrame(id, StringType.UTF8) { Text = text });
        }
        else if (!text.SequenceEqual(parsed.Text, StringComparer.Ordinal))
        {
            parsed.TextEncoding = StringType.UTF8;
            parsed.Text = text;
        }
    }

    private static string[]? TextOf(StoredFrame stored, TextInformationFrame parsed)
    {
        if (stored.ReadText() is not [var first, .. var rest] text || stored.Id != Id3Frames.TCON.Value)
        {
            return stored.ReadText();
        }

        // "(17)" refers to an ID3v1 genre, which TagLib resolves in the first value.
        return first.StartsWith('(')
            ? [.. parsed.Text, .. rest.SelectMany(SplitGenres)]
            : [.. text.SelectMany(SplitGenres)];
    }

    private static string[] SplitGenres(string value) =>
        value.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>Builds the ID3v2.4 date from the year, <c>TDAT</c> (day, then month) and <c>TIME</c>. TagLib reads the
    /// month first; here that is only the second choice. An impossible day or time is left out.</summary>
    private static void RestoreDate(Tag tag, IReadOnlyList<StoredFrame> stored)
    {
        if (FirstText(stored, Id3Frames.TDRC.Value) is not { Length: 4 } year
            || FirstText(stored, DayAndMonth) is not { } dayAndMonth
            || TextInformationFrame.Get(tag, Id3Frames.TDRC.Value, StringType.UTF8, create: false) is not { } frame)
        {
            return;
        }

        string date = year;
        if (DateOnly.TryParseExact(year + dayAndMonth, DayAndMonthFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateOnly day))
        {
            date = day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (TimeOnly.TryParseExact(FirstText(stored, Time), "HHmm", CultureInfo.InvariantCulture, DateTimeStyles.None, out TimeOnly time))
            {
                date += time.ToString("'T'HH:mm", CultureInfo.InvariantCulture);
            }
        }

        frame.TextEncoding = StringType.UTF8;
        frame.Text = [date];
        tag.RemoveFrames(DayAndMonth);
        tag.RemoveFrames(Time);
    }

    private static string? FirstText(IEnumerable<StoredFrame> stored, string id) =>
        stored.FirstOrDefault(frame => frame.Id == id)?.ReadText() is [var first, ..] ? first.Trim() : null;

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

    private sealed record StoredFrame(string StoredId, string Id, ByteVector Body)
    {
        /// <summary>The text values without trailing empty ones, or null when the encoding byte is not valid.</summary>
        internal string[]? ReadText()
        {
            var encoding = (StringType)Body[0];
            if (!Enum.IsDefined(encoding))
            {
                return null;
            }

            string[] text = Body.ToStrings(encoding, 1);
            return text[..(Array.FindLastIndex(text, value => value.Length > 0) + 1)];
        }
    }
}
