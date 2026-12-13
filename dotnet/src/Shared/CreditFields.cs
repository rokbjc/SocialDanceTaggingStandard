using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Sync;

namespace SocialDanceTaggingStandard.Shared;

/// <summary>
/// Credits in a container that stores named text fields. Reading returns them grouped by field, so the order between
/// different roles is not kept. Writing replaces every credit field of the group.
/// </summary>
internal sealed class CreditFields(
    Func<TagKey, IReadOnlyList<string>> read,
    Action<TagKey, IReadOnlyList<string>> write)
{
    internal IReadOnlyList<InvolvedPerson> ReadInvolvedPeople() =>
    [
        .. CreditTagNames.Roles.SelectMany(role => ReadValues(role.Name).Select(person => new InvolvedPerson(role.Role, person))),
        .. ReadValues(CreditTagNames.OtherRoles).Select(CreditText.Parse).Select(credit => new InvolvedPerson(credit.Credit, credit.Person)),
    ];

    internal void WriteInvolvedPeople(IEnumerable<InvolvedPerson> people)
    {
        ILookup<TagKey, InvolvedPerson> byName = people
            .Where(person => !string.IsNullOrWhiteSpace(person.Name))
            .ToLookup(person => CreditTagNames.ByRole.GetValueOrDefault((person.Role ?? string.Empty).Trim(), CreditTagNames.OtherRoles));

        foreach ((_, TagKey name) in CreditTagNames.Roles)
        {
            write(name, [.. byName[name].Select(person => person.Name)]);
        }

        write(CreditTagNames.OtherRoles, [.. byName[CreditTagNames.OtherRoles].Select(person => CreditText.Format(person.Name, person.Role))]);
    }

    internal IReadOnlyList<MusicianCredit> ReadMusicians() =>
        [.. ReadValues(CreditTagNames.Musicians).Select(CreditText.Parse).Select(credit => new MusicianCredit(credit.Credit, credit.Person))];

    internal void WriteMusicians(IEnumerable<MusicianCredit> credits) =>
        write(CreditTagNames.Musicians,
        [
            .. credits
                .Where(credit => !string.IsNullOrWhiteSpace(credit.Name))
                .Select(credit => CreditText.Format(credit.Name, credit.Instrument)),
        ]);

    private IReadOnlyList<string> ReadValues(TagKey name) => MultiValueText.Split(read(name));
}
