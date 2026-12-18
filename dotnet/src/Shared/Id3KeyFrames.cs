using SocialDanceTaggingStandard.Id3;
using TagLib;
using TagLib.Id3v2;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Shared;

/// <summary>
/// The key, lyrics and ReplayGain frames of an ID3v2 tag. The key and the lyrics read as TagLib's own
/// <c>InitialKey</c> and <c>Lyrics</c> read them, so text that a consumer hashed through TagLib hashes the same here.
/// A write keeps the encoding of the frame it replaces when the new text fits it, and uses UTF-8 otherwise.
/// </summary>
internal static class Id3KeyFrames
{
    private static readonly Id3FrameId LyricsFrame = new("USLT");
    private static readonly Id3UserTextDescription ReplayGainTrackGainText = new("REPLAYGAIN_TRACK_GAIN");

    /// <summary>The text of the first <c>TKEY</c> frame, its strings joined with <c>"; "</c>; null when empty.</summary>
    internal static string? InitialKey(Id3v2Tag tag) => tag.InitialKey;

    internal static void SetInitialKey(Id3v2Tag tag, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            tag.RemoveFrames(Id3Frames.TKEY.Value);
            return;
        }

        List<TextInformationFrame> frames = [.. tag.GetFrames<TextInformationFrame>(Id3Frames.TKEY.Value)];
        if (frames is [var only] && only.Text is [var current] && string.Equals(current, value, StringComparison.Ordinal))
        {
            return;
        }

        foreach (TextInformationFrame surplus in frames.Skip(1))
        {
            tag.RemoveFrame(surplus);
        }

        TextInformationFrame frame = frames.FirstOrDefault() ?? AddKeyFrame(tag);
        frame.TextEncoding = Id3TextEncodings.For(frame.TextEncoding, value);
        frame.Text = [value];
    }

    /// <summary>The text of the <c>USLT</c> frame TagLib prefers: empty description and the process language first;
    /// null when there is none or it is empty.</summary>
    internal static string? Lyrics(Id3v2Tag tag) => tag.Lyrics is { Length: > 0 } lyrics ? lyrics : null;

    /// <summary>Replaces every <c>USLT</c> frame with one of empty description, in the language of the frame
    /// <see cref="Lyrics"/> read, else <see cref="Id3Language.Unspecified"/>.</summary>
    internal static void SetLyrics(Id3v2Tag tag, string? value)
    {
        List<UnsynchronisedLyricsFrame> frames = [.. tag.GetFrames<UnsynchronisedLyricsFrame>(LyricsFrame.Value)];
        if (frames is [var only] && string.IsNullOrEmpty(only.Description) && string.Equals(only.Text, value, StringComparison.Ordinal))
        {
            return;
        }

        UnsynchronisedLyricsFrame? read = UnsynchronisedLyricsFrame.GetPreferred(tag, string.Empty, Id3v2Tag.Language);
        foreach (UnsynchronisedLyricsFrame frame in frames)
        {
            tag.RemoveFrame(frame);
        }

        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        tag.AddFrame(new UnsynchronisedLyricsFrame(
            string.Empty,
            read?.Language ?? Id3Language.Unspecified.Value,
            Id3TextEncodings.For(read?.TextEncoding ?? StringType.UTF8, value))
        {
            Text = value,
        });
    }

    /// <summary>The first non-blank text of the <c>TXXX</c> frames named <c>REPLAYGAIN_TRACK_GAIN</c> in any case, in
    /// file order; null when there is none.</summary>
    internal static string? ReplayGainTrackGain(Id3v2Tag tag) =>
        tag.GetFrames<UserTextInformationFrame>()
            .Where(frame => string.Equals(frame.Description, ReplayGainTrackGainText.Value, StringComparison.OrdinalIgnoreCase))
            .SelectMany(frame => frame.Text)
            .FirstOrDefault(text => !string.IsNullOrWhiteSpace(text));

    /// <summary>The gain <paramref name="text"/> holds; null when it is null or not a number.</summary>
    internal static Decibels? Gain(string? text) => Decibels.TryParse(text, out Decibels gain) ? gain : null;

    private static TextInformationFrame AddKeyFrame(Id3v2Tag tag)
    {
        var frame = new TextInformationFrame(Id3Frames.TKEY.Value, StringType.UTF8);
        tag.AddFrame(frame);
        return frame;
    }
}
