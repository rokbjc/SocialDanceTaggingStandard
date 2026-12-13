namespace SocialDanceTaggingStandard.Vorbis;

/// <summary>The name of a Vorbis comment field, for example <c>SDTS_DANCES</c>. Names ignore case.</summary>
public readonly record struct VorbisFieldName(string Value)
{
    /// <inheritdoc />
    public override string ToString() => Value;
}
