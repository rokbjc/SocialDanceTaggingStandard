using SocialDanceTaggingStandard.Shared;
using TagLib;
using TagLib.Id3v2;
using File = TagLib.File;
using Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Id3;

/// <summary>
/// Saves a TagLib# file so that its ID3v2 tag loses nothing. A Latin-1 text, user text, comment, lyrics, synchronised
/// lyrics, terms of use or attachment frame whose text no longer fits Latin-1 is written as UTF-8; a <c>WXXX</c> frame is
/// not read, because TagLib# 2.3.0 loses its fields once it parses them. A frame whose values equal those of the frame
/// at its place in the ID3v2.4 tag on disk is written back with the stored bytes, and <c>TMCL</c> is kept although
/// TagLib# 2.3.0 drops it.
/// </summary>
internal static class Id3TagSave
{
    private const byte Id3v24 = 4;
    private const string UserTextId = "TXXX";
    private const string LyricsId = "USLT";
    private const string PrivateId = "PRIV";
    private const string KeySeparator = "\0";

    private const FrameFlags FormatFlags = FrameFlags.Compression | FrameFlags.Encryption | FrameFlags.Unsynchronisation
        | FrameFlags.DataLengthIndicator | FrameFlags.GroupingIdentity;

    internal static void Save(File file)
    {
        if (file.GetTag(TagTypes.Id3v2, create: false) is not Tag tag)
        {
            file.Save();
            return;
        }

        WidenLatin1(tag);
        Frame[] frames = [.. tag.GetFrames()];
        List<(Frame Original, Frame Carrier)> carriers = [.. KeptFrames(file, tag, frames)];
        Frame[] credits = [.. frames.Where(frame => IdOf(frame) == Id3Frames.TMCL.Value)];
        if (credits.Length > 0)
        {
            tag.PerformersRole = [];
            carriers.AddRange(credits
                .Where(credit => !carriers.Exists(carrier => ReferenceEquals(carrier.Original, credit)))
                .Select(credit => (credit, (Frame)new FrameCarrier(credit))));
        }

        foreach ((Frame original, Frame carrier) in carriers)
        {
            tag.ReplaceFrame(original, carrier);
        }

        try
        {
            file.Save();
        }
        finally
        {
            foreach ((Frame original, Frame carrier) in carriers)
            {
                tag.ReplaceFrame(carrier, original);
            }
        }
    }

    /// <summary>The ID3v2 header and tag body at the start of the file on disk now, when <paramref name="wanted"/> accepts
    /// the header; null when the file does not start with an ID3v2 tag.</summary>
    internal static (Header Header, ByteVector Body)? ReadTagAtStart(File file, Func<Header, bool> wanted)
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
            return wanted(header) ? (header, file.ReadBlock((int)header.TagSize)) : null;
        }
        finally
        {
            file.Mode = mode;
        }
    }

    private static void WidenLatin1(Tag tag)
    {
        foreach (Frame frame in tag.GetFrames())
        {
            switch (frame)
            {
                case UserTextInformationFrame userText:
                    userText.TextEncoding = Id3TextEncodings.For(userText.TextEncoding, [userText.Description, .. userText.Text]);
                    break;
                case TextInformationFrame text:
                    text.TextEncoding = Id3TextEncodings.For(text.TextEncoding, text.Text);
                    break;
                case CommentsFrame comment:
                    comment.TextEncoding = Id3TextEncodings.For(comment.TextEncoding, comment.Description, comment.Text);
                    break;
                case UnsynchronisedLyricsFrame lyrics:
                    lyrics.TextEncoding = Id3TextEncodings.For(lyrics.TextEncoding, lyrics.Description, lyrics.Text);
                    break;
                case SynchronisedLyricsFrame synchronised:
                    synchronised.TextEncoding = Id3TextEncodings.For(
                        synchronised.TextEncoding, [synchronised.Description, .. synchronised.Text.Select(entry => entry.Text)]);
                    break;
                case TermsOfUseFrame terms:
                    terms.TextEncoding = Id3TextEncodings.For(terms.TextEncoding, terms.Text);
                    break;
                case AttachmentFrame attachment:
                    attachment.TextEncoding = Id3TextEncodings.For(attachment.TextEncoding, attachment.Description, attachment.Filename);
                    break;
            }
        }
    }

    /// <summary>A carrier of the stored bytes for every frame whose values equal those of the frame at the same place
    /// among the stored frames with its key. Only an ID3v2.4 tag on disk without unsynchronisation qualifies.</summary>
    private static IEnumerable<(Frame Original, Frame Carrier)> KeptFrames(File file, Tag tag, IEnumerable<Frame> frames)
    {
        if (tag.Version != Id3v24
            || ReadTagAtStart(file, header => header.MajorVersion == Id3v24 && !header.Flags.HasFlag(HeaderFlags.Unsynchronisation))
                is not var (header, body))
        {
            yield break;
        }

        ILookup<string, ByteVector> stored = StoredFrames(header, body).ToLookup(frame => frame.Key, frame => frame.Bytes, StringComparer.Ordinal);
        var seen = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (Frame frame in frames)
        {
            string key = KeyOf(frame);
            int index = seen.GetValueOrDefault(key);
            seen[key] = index + 1;
            if (stored[key].ElementAtOrDefault(index) is { } bytes
                && ReadStored(() => SameValues(frame, Parse(frame, bytes)) ? bytes : null) is not null)
            {
                yield return (frame, new StoredFrameCarrier(bytes));
            }
        }
    }

    /// <summary>The stored frames that SDTS can compare. TagLib# skips a frame of size 0 when it reads the tag, so such a
    /// frame stands for no frame in memory.</summary>
    private static IEnumerable<StoredFrame> StoredFrames(Header header, ByteVector body)
    {
        int headerSize = (int)FrameHeader.Size(Id3v24);
        int offset = header.Flags.HasFlag(HeaderFlags.ExtendedHeader) ? (int)new ExtendedHeader(body, Id3v24).Size : 0;
        while (offset >= 0 && offset <= body.Count - headerSize && body[offset] != 0)
        {
            var frameHeader = new FrameHeader(body.Mid(offset, headerSize), Id3v24);
            long end = offset + headerSize + (long)frameHeader.FrameSize;
            if (end > body.Count)
            {
                yield break;
            }

            ByteVector bytes = body.Mid(offset, (int)(end - offset));
            offset = (int)end;
            if (frameHeader.FrameSize > 0 && (frameHeader.Flags & FormatFlags) == FrameFlags.None
                && ReadStored(() => ParseStored(frameHeader, bytes) is { } parsed ? new StoredFrame(KeyOf(parsed), bytes) : null) is { } stored)
            {
                yield return stored;
            }
        }
    }

    /// <summary>The result of <paramref name="read"/>, which parses stored bytes; null when TagLib# cannot parse them.</summary>
    private static T? ReadStored<T>(Func<T?> read)
        where T : class
    {
        try
        {
            return read();
        }
        catch (Exception exception) when (TagLibFileOpen.IsParseFault(exception))
        {
            // Recovery: a stored frame TagLib# cannot parse is not kept byte for byte; the save renders it from the tag.
            return null;
        }
    }

    private static Frame? ParseStored(FrameHeader header, ByteVector bytes) => header.FrameId.ToString(StringType.Latin1) switch
    {
        UserTextId => new UserTextInformationFrame(bytes, Id3v24),
        var id when id == Id3Frames.COMM.Value => new CommentsFrame(bytes, Id3v24),
        LyricsId => new UnsynchronisedLyricsFrame(bytes, Id3v24),
        PrivateId => new PrivateFrame(bytes, Id3v24),
        ['T', _, _, _] => new TextInformationFrame(bytes, Id3v24),
        _ => ParseAny(bytes),
    };

    private static Frame? Parse(Frame inMemory, ByteVector bytes) => inMemory switch
    {
        UserTextInformationFrame => new UserTextInformationFrame(bytes, Id3v24),
        TextInformationFrame => new TextInformationFrame(bytes, Id3v24),
        CommentsFrame => new CommentsFrame(bytes, Id3v24),
        PrivateFrame => new PrivateFrame(bytes, Id3v24),
        UnsynchronisedLyricsFrame => new UnsynchronisedLyricsFrame(bytes, Id3v24),
        _ => ParseAny(bytes),
    };

    private static Frame? ParseAny(ByteVector bytes)
    {
        int offset = 0;
        return FrameFactory.CreateFrame(bytes, null, ref offset, Id3v24, alreadyUnsynched: false);
    }

    private static string KeyOf(Frame frame) => frame switch
    {
        UserTextInformationFrame userText => string.Join(KeySeparator, UserTextId, userText.Description ?? ""),
        TextInformationFrame text => IdOf(text),
        CommentsFrame comment => string.Join(KeySeparator, IdOf(comment), comment.Description ?? "", comment.Language ?? ""),
        UnsynchronisedLyricsFrame lyrics => string.Join(KeySeparator, IdOf(lyrics), lyrics.Description ?? "", lyrics.Language ?? ""),
        PrivateFrame privateData => string.Join(KeySeparator, PrivateId, privateData.Owner ?? ""),
        _ => IdOf(frame),
    };

    private static bool SameValues(Frame inMemory, Frame? stored) => (inMemory, stored) switch
    {
        (TextInformationFrame text, TextInformationFrame other) => text.Text.SequenceEqual(other.Text, StringComparer.Ordinal),
        (CommentsFrame comment, CommentsFrame other) => string.Equals(comment.Text ?? "", other.Text ?? "", StringComparison.Ordinal),
        (UnsynchronisedLyricsFrame lyrics, UnsynchronisedLyricsFrame other) => string.Equals(lyrics.Text ?? "", other.Text ?? "", StringComparison.Ordinal),
        (PrivateFrame privateData, PrivateFrame other) => (privateData.PrivateData ?? new ByteVector()) == (other.PrivateData ?? new ByteVector()),
        (_, null) => false,
        _ => inMemory.GetType() == stored.GetType() && inMemory.Render(Id3v24) == stored.Render(Id3v24),
    };

    private static string IdOf(Frame frame) => frame.FrameId.ToString(StringType.Latin1);

    private sealed record StoredFrame(string Key, ByteVector Bytes);

    /// <summary>Writes the bytes a frame had on disk in place of the frame it stands for.</summary>
    private sealed class StoredFrameCarrier : Frame
    {
        private const string CarrierId = "XKEP";

        private readonly ByteVector _stored;

        internal StoredFrameCarrier(ByteVector stored)
            : base(CarrierId, Id3v24) => _stored = stored;

        public override ByteVector Render(byte version) => new(_stored);

        protected override void ParseFields(ByteVector data, byte version) => throw new NotSupportedException();

        protected override ByteVector RenderFields(byte version) => throw new NotSupportedException();
    }

    /// <summary>Hides a frame from TagLib under another id and writes the bytes of the hidden frame.</summary>
    private sealed class FrameCarrier : Frame
    {
        private const string CarrierId = "XMCL";

        private readonly Frame _hidden;

        internal FrameCarrier(Frame hidden)
            : base(CarrierId, Id3v24)
        {
            _hidden = hidden;
            Flags = hidden.Flags;
        }

        public override ByteVector Render(byte version)
        {
            _hidden.Flags = Flags;
            return _hidden.Render(version);
        }

        protected override void ParseFields(ByteVector data, byte version) => throw new NotSupportedException();

        protected override ByteVector RenderFields(byte version) => throw new NotSupportedException();
    }
}
