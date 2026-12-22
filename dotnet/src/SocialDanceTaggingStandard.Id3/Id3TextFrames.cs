using SocialDanceTaggingStandard.Shared;
using TagLib;
using TagLib.Id3v2;
using Id3v2Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Id3;

/// <summary>Writes the text frames of an ID3v2 tag by the SDTS encoding rule (<see cref="Id3TextEncodings"/>).</summary>
internal static class Id3TextFrames
{
    /// <summary>Writes <paramref name="values"/> verbatim into the first <paramref name="id"/> frame, which keeps its
    /// position, and removes the other frames with that id; adds a UTF-8 frame when there is none.</summary>
    internal static void Set(Id3v2Tag tag, Id3FrameId id, IReadOnlyList<string> values)
    {
        TextInformationFrame[] frames = [.. tag.GetFrames<TextInformationFrame>(id.Value).Where(frame => frame is not UserTextInformationFrame)];
        foreach (TextInformationFrame surplus in frames.Skip(1))
        {
            tag.RemoveFrame(surplus);
        }

        if (frames.FirstOrDefault() is not { } frame)
        {
            frame = new TextInformationFrame(id.Value, StringType.UTF8);
            tag.AddFrame(frame);
        }

        frame.TextEncoding = Id3TextEncodings.For(frame.TextEncoding, values);
        frame.Text = [.. values];
    }

    /// <summary>Writes one value as TagLib's text properties do, by the SDTS encoding rule: null or empty removes every
    /// <paramref name="id"/> frame.</summary>
    internal static void SetSingle(Id3v2Tag tag, Id3FrameId id, string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            tag.RemoveFrames(id.Value);
            return;
        }

        Set(tag, id, [value]);
    }
}
