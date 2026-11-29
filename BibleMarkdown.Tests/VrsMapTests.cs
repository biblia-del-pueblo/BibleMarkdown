using Xunit;

namespace BibleMarkdown.Tests;

/// <summary>Verse maps from Paratext versification files (.vrs): the mapping lines are read, everything else is skipped.</summary>
public sealed class VrsMapTests : IDisposable
{
    readonly string folder = Directory.CreateTempSubdirectory("bibmark-vrs-").FullName;
    public void Dispose() => Directory.Delete(folder, recursive: true);

    const string Vrs = """
        # comment
        PSA 1:6 2:12 3:8
        -PSA 3:9
        PSA 3:0 = PSA 3:1
        PSA 3:1-8 = PSA 3:2-9
        GEN 31:55 = GEN 32:1
        ESG 1:1 = EST 10:4
        """;

    (VerseMaps Map, Book Psalms) Load()
    {
        var transform = new Transform(folder);
        var psalms = new Book { Name = "Psalms", Number = 19, Language = "default" };
        transform.Books["default"].Add("Psalms", psalms);
        var file = Path.Combine(folder, "test.vrs");
        File.WriteAllText(file, Vrs);
        return (new VerseMaps(transform).Import(file)!, psalms);
    }

    Location At(Book book, int chapter, int verse) => new() { Book = book, Chapter = chapter, Verse = verse };

    [Fact]
    public void RangeIsShifted_AndTheVerseAfterItIsNot()
    {
        var (map, psalms) = Load();

        var first = map.Map(At(psalms, 3, 1));
        Assert.Equal((3, 2), (first.Chapter, first.Verse));
        var last = map.Map(At(psalms, 3, 8));
        Assert.Equal((3, 9), (last.Chapter, last.Verse));
        var after = map.Map(At(psalms, 3, 9));
        Assert.Equal((3, 9), (after.Chapter, after.Verse));
        var other = map.Map(At(psalms, 4, 1));
        Assert.Equal((4, 1), (other.Chapter, other.Verse));
    }

    [Fact]
    public void Verse0_IsMapped()
    {
        var (map, psalms) = Load();
        var zero = map.Map(At(psalms, 3, 0));
        Assert.Equal((3, 1), (zero.Chapter, zero.Verse));
    }
}
