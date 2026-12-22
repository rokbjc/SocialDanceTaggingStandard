using SocialDanceTaggingStandard.Shared;

namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>A TagLib# Ogg file that saves the pictures as the text it read.</summary>
internal sealed class OggTagFile(FileInfo file, TagLib.ReadStyle style) : TagLib.Ogg.File(file.FullName, style)
{
    private static readonly TagLib.Tag NoPictures = new TagLib.Ogg.XiphComment();

    private bool _isSaving;

    // Save decodes every picture of this tag without using the result, so one malformed cover would block the save.
    public override TagLib.Tag Tag => _isSaving ? NoPictures : base.Tag;

    internal static OggTagFile Open(FileInfo file, TagLib.ReadStyle style) =>
        TagLibFileOpen.Parse(file, () => new OggTagFile(file, style));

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
