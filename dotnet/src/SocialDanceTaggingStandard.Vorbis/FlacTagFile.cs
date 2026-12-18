using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Shared;

namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>A TagLib# FLAC file that saves even when a picture in its Vorbis comments is malformed.</summary>
internal sealed class FlacTagFile(FileInfo file, TagLib.ReadStyle style) : TagLib.Flac.File(file.FullName, style)
{
    private static readonly TagLib.Tag NoPictures = new TagLib.Ogg.XiphComment();

    private bool _isSaving;

    // Save decodes every picture of this tag without using the result, so one malformed cover would block the save.
    public override TagLib.Tag Tag => _isSaving ? NoPictures : base.Tag;

    /// <summary>Opens <paramref name="file"/> with its ID3v2.2 or ID3v2.3 text restored.</summary>
    internal static FlacTagFile Open(FileInfo file, TagLib.ReadStyle style) =>
        TagLibFileOpen.Open(file, () => new FlacTagFile(file, style), static opened => opened.RestoreLegacyId3Text());

    public override void Save()
    {
        _isSaving = true;
        try
        {
            base.Save();
        }
        finally
        {
            _isSaving = false;
        }
    }
}
