using SocialDanceTaggingStandard.Containers;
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
        .. CreditTagNames.Roles.SelectMany(role => MultiValueText.Split(read(role.Name)).Select(person => new InvolvedPerson(role.Role, person))),
        .. CreditText.Split(read(CreditTagNames.OtherRoles)).Select(CreditText.Parse).Select(credit => new InvolvedPerson(credit.Credit, credit.Person)),
    ];

    internal void WriteInvolvedPeople(IEnumerable<InvolvedPerson> people)
    {
        ILookup<TagKey, InvolvedPerson> byName = people
            .Where(person => !string.IsNullOrWhiteSpace(person.Name))
            .ToLookup(person => CreditTagNames.ByRole.GetValueOrDefault((person.Role ?? string.Empty).Trim(), CreditTagNames.OtherRoles));

        foreach ((_, TagKey name) in CreditTagNames.Roles)
        {
            write(name, MultiValueText.Split(byName[name].Select(person => person.Name)));
        }

        write(CreditTagNames.OtherRoles, [.. byName[CreditTagNames.OtherRoles].SelectMany(person => CreditText.FormatEach(person.Name, person.Role))]);
    }

    internal IReadOnlyList<MusicianCredit> ReadMusicians() =>
        [.. CreditText.Split(read(CreditTagNames.Musicians)).Select(CreditText.Parse).Select(credit => new MusicianCredit(credit.Credit, credit.Person))];

    internal void WriteMusicians(IEnumerable<MusicianCredit> credits) =>
        write(CreditTagNames.Musicians,
        [
            .. credits
                .Where(credit => !string.IsNullOrWhiteSpace(credit.Name))
                .SelectMany(credit => CreditText.FormatEach(credit.Name, credit.Instrument)),
        ]);
}
