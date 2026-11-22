using System.Text.Json.Nodes;
using Xunit;

namespace BibleMarkdown.Tests;

/// <summary>
/// The versification of a Bible in its info.json (InstallableBook.Versification), which the import of a SWORD module writes: the name that the module declares,
/// merged into an info.json that is there, with everything else in it kept.
/// </summary>
public sealed class InfoVersificationTests : IDisposable
{
    readonly string folder = Directory.CreateTempSubdirectory("bibmark-info-").FullName;
    string InfoPath => Path.Combine(folder, Importer.InfoFileName);

    public void Dispose() => Directory.Delete(folder, recursive: true);

    JsonObject Written() => (JsonObject)JsonNode.Parse(File.ReadAllText(InfoPath))!;

    // ---- the file ------------------------------------------------------------------------------------------

    [Fact]
    public void NoInfoJson_ANewOneHasTheVersification()
    {
        Assert.True(Importer.WriteInfoVersification(folder, "German"));

        var info = Written();
        Assert.Single(info);
        Assert.Equal("German", (string?)info["Versification"]);
    }

    [Fact]
    public void TheEntryThatIsReadHasIt()
    {
        Importer.WriteInfoVersification(folder, "Luther");

        var entry = new Transform(folder).Import.ReadInfo(folder);

        Assert.NotNull(entry);
        Assert.Equal("Luther", entry!.Versification);
    }

    [Fact]
    public void AnInfoJsonIsKept_OnlyTheVersificationIsAdded()
    {
        File.WriteAllText(InfoPath, """
            {
                "Name": "Schlachter",
                "EnglishName": "German Schlachter",
                "Language": "German",
                "Class": "Bible",
                "Publish": true
            }
            """);

        Assert.True(Importer.WriteInfoVersification(folder, "German"));

        var info = Written();
        Assert.Equal(new[] { "Name", "EnglishName", "Language", "Class", "Publish", "Versification" }, info.Select(p => p.Key)); // in the order they were, the new one last
        Assert.Equal("Schlachter", (string?)info["Name"]);
        Assert.Equal("German Schlachter", (string?)info["EnglishName"]);
        Assert.Equal("Bible", (string?)info["Class"]);
        Assert.True((bool?)info["Publish"]);
        Assert.Equal("German", (string?)info["Versification"]);
    }

    [Fact]
    public void ItIsSetUnderTheSpellingTheFileHas_NotAddedASecondTime()
    {
        File.WriteAllText(InfoPath, """{ "Name": "X", "versification": "KJV" }""");

        Assert.True(Importer.WriteInfoVersification(folder, "Luther"));

        var info = Written();
        Assert.Equal(new[] { "Name", "versification" }, info.Select(p => p.Key));
        Assert.Equal("Luther", (string?)info["versification"]);
    }

    [Fact]
    public void TheSameVersification_TheFileIsNotTouched()
    {
        var original = """{ "Name": "X",   "Versification": "KJV" }""";
        File.WriteAllText(InfoPath, original);

        Assert.False(Importer.WriteInfoVersification(folder, "KJV"));

        Assert.Equal(original, File.ReadAllText(InfoPath));
    }

    [Fact]
    public void CommentsAndATrailingComma_AreReadAsTheReadingOfInfoJsonDoes()
    {
        File.WriteAllText(InfoPath, """
            {
                // written by hand
                "Name": "X",
                "Publish": false, /* the last one has a comma */
            }
            """);

        Assert.True(Importer.WriteInfoVersification(folder, "Synodal"));

        var info = Written();
        Assert.Equal("X", (string?)info["Name"]);
        Assert.False((bool?)info["Publish"]);
        Assert.Equal("Synodal", (string?)info["Versification"]);
    }

    [Fact]
    public void LettersAreWrittenAsLetters()
    {
        File.WriteAllText(InfoPath, """{ "Name": "Español", "Language": "Spanish" }""");

        Importer.WriteInfoVersification(folder, "KJV");

        var text = File.ReadAllText(InfoPath);
        Assert.Contains("Español", text);
        Assert.DoesNotContain("\\u00F1", text, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("{ this is not json")]
    [InlineData("[ 1, 2 ]")]
    [InlineData("\"just a string\"")]
    public void AnInfoJsonThatIsNotValid_ThrowsAndIsLeftAsItIs(string content)
    {
        File.WriteAllText(InfoPath, content);

        Assert.Throws<InvalidDataException>(() => Importer.WriteInfoVersification(folder, "KJV"));

        Assert.Equal(content, File.ReadAllText(InfoPath));
    }

    [Fact]
    public void TheFolderIsMadeWhenItIsNotThere()
    {
        var inner = Path.Combine(folder, "books", "German");

        Assert.True(Importer.WriteInfoVersification(inner, "German"));

        Assert.True(File.Exists(Path.Combine(inner, Importer.InfoFileName)));
    }

    [Fact]
    public void AnEntryWithoutVersification_IsWrittenAsItWas()
    {
        // The property is not written when it is null (JsonIgnoreCondition.WhenWritingNull): the entries of the settings and of the index are as they were.
        var entry = new Transform(folder).Import;
        File.WriteAllText(InfoPath, """{ "Name": "X" }""");

        Assert.Null(entry.ReadInfo(folder)!.Versification);
    }

    // ---- the name that a module declares -----------------------------------------------------------------------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void NoVersificationInTheConf_IsKJV(string? declared) => Assert.Equal("KJV", SwordModule.DeclaredVersification(declared));

    [Fact]
    public void AKnownVersification_HasTheNameOfItsTable()
    {
        var known = SwordVersification.Find("German");
        Assert.NotNull(known); // the table of SWORD is built in

        Assert.Equal(known!.Name, SwordModule.DeclaredVersification("german"));
        Assert.Equal(known.Name, SwordModule.DeclaredVersification("  GERMAN "));
    }

    [Fact]
    public void AVersificationThatIsNotKnown_KeepsItsName()
    {
        Assert.Equal("NoSuchSystem", SwordModule.DeclaredVersification("  NoSuchSystem "));
    }
}
