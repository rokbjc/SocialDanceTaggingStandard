using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using SocialDanceTaggingStandard.TestKit;
using Xunit;

namespace SocialDanceTaggingStandard.ContainerOnlyTests;

public sealed class NamesNoBindingTypeTests
{
    private static readonly string[] BindingNamespaces =
    [
        "SocialDanceTaggingStandard.Id3",
        "SocialDanceTaggingStandard.Mp4",
        "SocialDanceTaggingStandard.Vorbis",
    ];

    public static TheoryData<string> Assemblies =>
    [
        typeof(NamesNoBindingTypeTests).Assembly.GetName().Name ?? throw new InvalidOperationException("The test assembly has a name."),
        typeof(SyntheticMp4).Assembly.GetName().Name ?? throw new InvalidOperationException("The TestKit assembly has a name."),
    ];

    [Theory]
    [MemberData(nameof(Assemblies))]
    public void NamesNoBindingType(string assemblyName)
    {
        Assembly assembly = Assembly.Load(assemblyName);
        using FileStream stream = new FileInfo(assembly.Location).OpenRead();
        using var pe = new PEReader(stream);
        MetadataReader metadata = pe.GetMetadataReader();

        string[] typeReferences = [.. metadata.TypeReferences.Select(handle => FullNameOf(metadata, handle))];
        string[] memberReferences = [.. metadata.MemberReferences
            .Select(handle => metadata.GetMemberReference(handle))
            .Where(member => member.Parent.Kind == HandleKind.TypeReference)
            .Select(member => FullNameOf(metadata, (TypeReferenceHandle)member.Parent) + "::" + metadata.GetString(member.Name))];
        string[] assemblyReferences = [.. metadata.AssemblyReferences.Select(handle => metadata.GetString(metadata.GetAssemblyReference(handle).Name))];

        string[] bindingNames =
        [
            .. typeReferences.Where(IsBindingName),
            .. memberReferences.Where(IsBindingName),
            .. assemblyReferences.Where(name => BindingNamespaces.Contains(name, StringComparer.Ordinal)),
        ];

        Assert.Contains(typeReferences, name => name.StartsWith("SocialDanceTaggingStandard.", StringComparison.Ordinal));
        Assert.Empty(bindingNames);
    }

    private static bool IsBindingName(string fullName) =>
        BindingNamespaces.Any(binding => fullName.StartsWith(binding + ".", StringComparison.Ordinal));

    private static string FullNameOf(MetadataReader metadata, TypeReferenceHandle handle)
    {
        TypeReference type = metadata.GetTypeReference(handle);
        string name = metadata.GetString(type.Name);
        return type.ResolutionScope.Kind == HandleKind.TypeReference
            ? FullNameOf(metadata, (TypeReferenceHandle)type.ResolutionScope) + "+" + name
            : metadata.GetString(type.Namespace) + "." + name;
    }
}
