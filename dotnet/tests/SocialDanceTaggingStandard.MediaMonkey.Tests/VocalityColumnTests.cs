using SocialDanceTaggingStandard.Containers;
using SocialDanceTaggingStandard.MediaMonkey;
using SocialDanceTaggingStandard.Sync;
using SocialDanceTaggingStandard.Taxonomy;
using SocialDanceTaggingStandard.TestKit;
using SocialDanceTaggingStandard.Vorbis;
using Xunit;

namespace SocialDanceTaggingStandard.Tests;

public sealed class VocalityColumnTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("sdts-mm-vocality-");

    public void Dispose() => _directory.Delete(recursive: true);

    [Theory]
    [InlineData("Vocal", "Male", "Vocal Male")]
    [InlineData("Feature", "Female", "Feature Female")]
    [InlineData("Scat", "Duet", "Scat Duet")]
    [InlineData("Instrumental", null, "Instrumental")]
    [InlineData(null, "Group", "Group")]
    [InlineData(null, null, null)]
    [InlineData("  ", " ", null)]
    public void Join_PutsTheLeadVocalAfterTheVocality(string? vocality, string? leadVocal, string? column) =>
        Assert.Equal(column, VocalityColumn.Join(vocality, leadVocal));

    [Theory]
    [InlineData("Vocal Male", "Vocal", "Male")]
    [InlineData("Feature Female", "Feature", "Female")]
    [InlineData(" scat  duet ", "Scat", "Duet")]
    [InlineData("vocal male", "Vocal", "Male")]
    [InlineData("Instrumental", "Instrumental", null)]
    [InlineData("Male", "Vocal", "Male")] // a vocality written before spec 0.3.0
    [InlineData("Vocal Male (featured)", "Vocal Male (featured)", null)] // a legacy form stays whole for the taxonomy
    [InlineData("", null, null)]
    [InlineData(null, null, null)]
    public void Split_TakesATrailingLeadVocalName(string? column, string? vocality, string? leadVocal) =>
        Assert.Equal((vocality, leadVocal), VocalityColumn.Split(column));

    [Theory]
    [InlineData("Vocal", "Male")]
    [InlineData("Feature", "Female")]
    [InlineData("Instrumental", null)]
    public void Split_ReversesJoin(string vocality, string? leadVocal) =>
        Assert.Equal((vocality, leadVocal), VocalityColumn.Split(VocalityColumn.Join(vocality, leadVocal)));

    [Fact]
    public void Mirror_ExportsBothFieldsToCustom3_AndImportsAnEditBackIntoBoth()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.opus"));
        SyntheticOpus.Write(file, "SDTS_VOCALITY=Feature", "SDTS_LEAD_VOCAL=Female");

        SyncOnce(file);
        Assert.Contains("CUSTOM3=Feature Female", SyntheticOpus.ReadComments(file));

        using (ISdtsContainer edited = new OggFile(file))
        {
            edited.UserText.Set(MmNamedColumns.Custom3, "Vocal Male");
            edited.Save();
        }

        SyncOnce(file);
        IReadOnlyList<string> comments = SyntheticOpus.ReadComments(file);
        Assert.Contains("SDTS_VOCALITY=Vocal", comments);
        Assert.Contains("SDTS_LEAD_VOCAL=Male", comments);
    }

    [Fact]
    public void Mirror_RemovesTheLeadVocal_WhenMediaMonkeyMarksTheTrackInstrumental()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.opus"));
        SyntheticOpus.Write(file, "SDTS_VOCALITY=Vocal", "SDTS_LEAD_VOCAL=Male");
        SyncOnce(file);

        using (ISdtsContainer edited = new OggFile(file))
        {
            edited.UserText.Set(MmNamedColumns.Custom3, "Instrumental");
            edited.Save();
        }

        SyncOnce(file);
        IReadOnlyList<string> comments = SyntheticOpus.ReadComments(file);
        Assert.Contains("SDTS_VOCALITY=Instrumental", comments);
        Assert.DoesNotContain(comments, c => c.StartsWith("SDTS_LEAD_VOCAL=", StringComparison.Ordinal));
    }

    [Fact]
    public void TaxonomyTranslator_KeepsTheLeadVocal_OnExportAndOnTheNextSync()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.opus"));
        SyntheticOpus.Write(file, "SDTS_VOCALITY=Vocal", "SDTS_LEAD_VOCAL=Male");

        SyncOnce(file, Taxonomy);
        SyncOnce(file, Taxonomy);

        IReadOnlyList<string> comments = SyntheticOpus.ReadComments(file);
        Assert.Contains("CUSTOM3=Vocal Male", comments);
        Assert.Contains("SDTS_VOCALITY=Vocal", comments);
        Assert.Contains("SDTS_LEAD_VOCAL=Male", comments);
    }

    [Theory]
    [InlineData("Vocal Female (featured)", "Feature", "Female")]
    [InlineData("VXM", "Feature", "Male")]
    [InlineData("Male Vocal", "Vocal", "Male")]
    public void TaxonomyTranslator_ImportsALegacyColumnIntoBothFields(string column, string vocality, string leadVocal)
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.opus"));
        SyntheticOpus.Write(file, $"CUSTOM3={column}");

        using (var mirror = new MediaMonkeyMirror(new OggFile(file), translator: Taxonomy, ownsFile: true))
        {
            mirror.Import();
            mirror.Flush();
        }

        IReadOnlyList<string> comments = SyntheticOpus.ReadComments(file);
        Assert.Contains($"SDTS_VOCALITY={vocality}", comments);
        Assert.Contains($"SDTS_LEAD_VOCAL={leadVocal}", comments);
    }

    [Fact]
    public void WriteCanonical_ChangesOneField_AndKeepsTheOther()
    {
        var file = new FileInfo(Path.Join(_directory.FullName, "song.opus"));
        SyntheticOpus.Write(file, "SDTS_VOCALITY=Vocal", "SDTS_LEAD_VOCAL=Male");

        using (var mirror = new MediaMonkeyMirror(new OggFile(file), ownsFile: true))
        {
            mirror.WriteCanonical(FieldIds.Vocality.Value, "Feature");
            Assert.Equal("Feature", mirror.GetCanonical(FieldIds.Vocality.Value));
            Assert.Equal("Male", mirror.GetCanonical(FieldIds.LeadVocal.Value));

            mirror.WriteCanonical(FieldIds.LeadVocal.Value, "Female");
            Assert.Equal("Feature", mirror.GetCanonical(FieldIds.Vocality.Value));
            Assert.Equal("Female", mirror.GetCanonical(FieldIds.LeadVocal.Value));
            mirror.Flush();
        }

        Assert.Contains("CUSTOM3=Feature Female", SyntheticOpus.ReadComments(file));
        using (var mirror = new MediaMonkeyMirror(new OggFile(file), ownsFile: true))
        {
            SyncReport report = mirror.Sync();
            Assert.All(report.Fields, r => Assert.Equal(FieldSyncOutcome.Unchanged, r.Outcome));
        }
    }

    private static readonly TaxonomyValueTranslator Taxonomy = new(SocialDanceVocabulary.LoadDefault());

    private static void SyncOnce(FileInfo file, IValueTranslator? translator = null)
    {
        using var mirror = new MediaMonkeyMirror(new OggFile(file), translator: translator, ownsFile: true);
        mirror.Sync();
        mirror.Flush();
    }
}
