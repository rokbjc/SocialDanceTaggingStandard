namespace SocialDanceTaggingStandard.Containers;

/// <summary>The rating one owner gave a track, as a 0-255 POPM byte, and where the container stores it.</summary>
/// <param name="Owner">The owner of the rating.</param>
/// <param name="PopmByte">The rating as a POPM byte, 1-255; an owner without a rating is not listed.</param>
/// <param name="Source">The frame, atom or field that holds it, for example <c>POPM:no@email</c> or
/// <c>RATING:owner</c>.</param>
public readonly record struct OwnedRating(PopmOwner Owner, int PopmByte, SourceKey Source);
