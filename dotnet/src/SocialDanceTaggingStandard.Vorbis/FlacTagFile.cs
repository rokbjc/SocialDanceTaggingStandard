namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>A TagLib# FLAC file that saves even when a picture in its Vorbis comments is malformed.</summary>
internal sealed class FlacTagFile(FileInfo file) : TagLib.Flac.File(file.FullName)
{
    private static readonly TagLib.Tag NoPictures = new TagLib.Ogg.XiphComment();

    private bool _isSaving;

    // Save decodes every picture of this tag without using the result, so one malformed cover would block the save.
    public override TagLib.Tag Tag => _isSaving ? NoPictures : base.Tag;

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
