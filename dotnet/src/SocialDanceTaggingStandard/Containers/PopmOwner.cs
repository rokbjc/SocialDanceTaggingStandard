namespace SocialDanceTaggingStandard.Containers;

/// <summary>
/// The owner of a rating: the email or owner key that selects which application's popularimeter (rating) byte to read
/// or write, for example <c>no@email</c>. It is the owner of an ID3 <c>POPM</c> frame and of a Vorbis
/// <c>RATING:&lt;owner&gt;</c> field. Typed so it cannot collide with a frame id or a user-text key.
/// </summary>
/// <param name="Value">The owner identifier.</param>
public readonly record struct PopmOwner(string Value)
{
    /// <summary>The raw owner string.</summary>
    public override string ToString() => Value;

    /// <summary>The owner of the <c>rating</c> field (<c>no@email</c>): the MM5/JRiver-compatible slot.</summary>
    public static readonly PopmOwner Default = new(FieldSources.DefaultRatingOwner);
}
