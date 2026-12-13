using TagLib;
using TagLib.Id3v2;
using File = TagLib.File;
using Tag = TagLib.Id3v2.Tag;

namespace SocialDanceTaggingStandard.Id3;

/// <summary>Saves a TagLib# file without losing its musician credits.</summary>
public static class MusicianCreditSaveExtensions
{
    extension(File file)
    {
        /// <summary>
        /// Saves the file and keeps its TMCL frame. <see cref="File.Save"/> of TagLib# 2.3.0 removes TMCL unless the
        /// caller used <see cref="TagLib.Tag.PerformersRole"/>. When both exist, the TMCL frame wins and
        /// <see cref="TagLib.Tag.PerformersRole"/> is cleared.
        /// </summary>
        public void SaveKeepingMusicianCredits()
        {
            ArgumentNullException.ThrowIfNull(file);

            if (file.GetTag(TagTypes.Id3v2, create: false) is not Tag tag
                || tag.GetFrames(Id3Frames.TMCL.Value).ToArray() is not { Length: > 0 } credits)
            {
                file.Save();
                return;
            }

            FrameCarrier[] carriers = [.. credits.Select(frame => new FrameCarrier(frame))];
            tag.PerformersRole = [];
            Replace(tag, credits, carriers);
            try
            {
                file.Save();
            }
            finally
            {
                Replace(tag, carriers, credits);
            }
        }
    }

    private static void Replace(Tag tag, IEnumerable<Frame> removed, IEnumerable<Frame> added)
    {
        foreach (Frame frame in removed)
        {
            tag.RemoveFrame(frame);
        }

        foreach (Frame frame in added)
        {
            tag.AddFrame(frame);
        }
    }

    /// <summary>Hides a frame from TagLib under another id and writes the bytes of the hidden frame.</summary>
    private sealed class FrameCarrier : Frame
    {
        private const string CarrierId = "XMCL";
        private const byte Id3v24 = 4;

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
