using SocialDanceTaggingStandard.Sync;

namespace SocialDanceTaggingStandard.Shared;

internal static class CreditRoles
{
    /// <summary>The TIPL token of a role that SDTS names, from any of its spellings; any other role unchanged.</summary>
    internal static string Normalize(string? role)
    {
        string text = role ?? string.Empty;
        return CreditTagNames.ByRole.TryGetValue(text.Trim(), out TagKey name)
            ? CreditTagNames.Roles.First(known => known.Name == name).Role
            : text;
    }
}
