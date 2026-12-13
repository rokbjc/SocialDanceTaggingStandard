using System.Text.Json;
using SocialDanceTaggingStandard.Files;
using SocialDanceTaggingStandard.Id3;
using SocialDanceTaggingStandard.Sync;
using SocialDanceTaggingStandard.Taxonomy;
using SocialDanceTaggingStandard.TestKit;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

/// <summary>Runs <c>conformance/vectors/reader/unknown-fields.json</c> against a saved file of every format.</summary>
public sealed class UnknownContentTests : IDisposable
{
    private static readonly SocialDanceVocabulary Vocabulary = SocialDanceVocabulary.LoadDefault();

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-unknown-");

    public void Dispose() => _directory.Delete(recursive: true);

    public static TheoryData<string, string> Cases()
    {
        var data = new TheoryData<string, string>();
        using JsonDocument vectors = Load();
        foreach (JsonElement vector in vectors.RootElement.GetProperty("cases").EnumerateArray())
        {
            foreach (string file in (string[])["song.mp3", "song.m4a", "song.opus", "song.flac"])
            {
                data.Add(file, vector.GetProperty("name").GetString()!);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void UnknownContent_IsIgnoredOnRead_AndKeptOnWrite(string fileName, string caseName)
    {
        using JsonDocument vectors = Load();
        JsonElement vector = vectors.RootElement.GetProperty("cases").EnumerateArray()
            .Single(c => c.GetProperty("name").GetString() == caseName);
        JsonElement tags = vector.GetProperty("tags");
        FileInfo file = SyntheticAudio.Write(_directory, fileName);
        SdtsFile.Edit(file, sdts =>
        {
            foreach (JsonProperty tag in tags.EnumerateObject())
            {
                sdts.Container.UserText.Set(new TagKey(tag.Name), tag.Value.GetString());
            }
        });

        using (SdtsFile read = SdtsFile.Open(file))
        {
            foreach (JsonProperty expected in vector.GetProperty("expect").EnumerateObject())
            {
                AssertField(read, expected.Name, expected.Value);
            }
        }

        SdtsFile.Edit(file, sdts => sdts.Dances = ["Balboa"]);

        using SdtsFile saved = SdtsFile.Open(file);
        Assert.Equal(["Balboa"], saved.Dances);
        foreach (string name in Strings(vector.GetProperty("kept")))
        {
            Assert.Equal(tags.GetProperty(name).GetString(), saved.Container.UserText.Get(new TagKey(name)));
        }
    }

    private static void AssertField(SdtsFile read, string field, JsonElement expected)
    {
        switch (field)
        {
            case "dance":
                Assert.Equal(Strings(expected), read.Dances);
                break;
            case "dance_terms":
                Assert.Equal(Strings(expected), read.Dances.Select(value => Vocabulary.Dance().Resolve(value).Canonical));
                break;
            case "routine_terms":
                Assert.Equal(Strings(expected), read.Routines.Select(value => Vocabulary.Routine().Resolve(value).Canonical));
                break;
            case "gate_crc":
                Assert.All(expected.EnumerateObject(), gate => Assert.Equal(gate.Value.GetString(), read.Gates.GetCrc(new FieldId(gate.Name))));
                break;
            case "artist_country":
                Assert.Equal(Strings(expected), read.ArtistCountries);
                break;
            case "ending_type":
                Assert.Equal(JsonValueKind.Null, expected.ValueKind);
                Assert.Null(read.EndingType);
                break;
            case "confirmed_gates":
                Assert.All(Strings(expected), id => Assert.True(read.Gates.IsConfirmed(new FieldId(id))));
                break;
            case "regions":
                Assert.Equal(Strings(expected), read.Regions.Select(r => FormattableString.Invariant(
                    $"{r.StartMs}:{r.EndMs}:{r.Kind.ToString().ToLowerInvariant()}")));
                break;
            default:
                throw new InvalidOperationException($"The vector names the field '{field}', which this test does not read.");
        }
    }

    private static IEnumerable<string> Strings(JsonElement array) => array.EnumerateArray().Select(item => item.GetString()!);

    private static JsonDocument Load() =>
        JsonDocument.Parse(File.ReadAllText(ConformancePaths.Resolve("conformance/vectors/reader/unknown-fields.json")));
}
