using TagLib;

namespace SocialDanceTaggingStandard.Mp4;

internal static class BoxNames
{
    internal static readonly ByteVector Meta = "meta";
    internal static readonly ByteVector ItemList = "ilst";
    internal static readonly ByteVector Freeform = "----";
    internal static readonly ByteVector Mean = "mean";
    internal static readonly ByteVector Name = "name";
    internal static readonly ByteVector Movie = "moov";
    internal static readonly ByteVector MovieFragment = "moof";
}
