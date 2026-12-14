namespace SocialDanceTaggingStandard.Mp4;

/// <summary>The four-character type of a tag atom in the iTunes item list, for example <c>©gen</c>.</summary>
public readonly record struct Mp4AtomType(string Value)
{
    /// <inheritdoc />
    public override string ToString() => Value;
}

/// <summary>The name of a freeform <c>----</c> atom under the mean <see cref="Mean"/>, for example <c>SDTS_DANCES</c>.</summary>
public readonly record struct Mp4FreeformName(string Value)
{
    /// <summary>The mean (namespace) of every freeform atom that SDTS and MediaMonkey use.</summary>
    public const string Mean = "com.apple.iTunes";

    /// <inheritdoc />
    public override string ToString() => Value;
}
