using Xunit;

namespace BibleMarkdown.Tests;

/// <summary>Mapping verses between the versifications of SWORD, through KJV (see SwordVersification.ToKjv / FromKjv).</summary>
public sealed class VersificationMappingTests
{
    const int Psalms = 19, Numbers = 4, Revelation = 66;

    static SwordVersification System(string name) => SwordVersification.Find(name) ?? throw new Exception(name + " is not known");

    // ---- the rules of SWORD ------------------------------------------------------------------------------

    [Theory]
    [InlineData("NRSV", true), InlineData("Synodal", true), InlineData("Vulg", true), InlineData("Calvin", true), InlineData("DarbyFr", true), InlineData("Segond", true)]
    [InlineData("German", false), InlineData("Luther", false), InlineData("KJV", false), InlineData("LXX", false)]
    public void OnlyTheSystemsThatSwordHasRulesFor_HaveThem(string name, bool has) => Assert.Equal(has, System(name).HasMappingRules);

    [Fact]
    public void NRSV_TwoVersesOfRevelationAreTheFirstOfTheNextChapter()
    {
        Assert.Equal((13, 1), System("NRSV").ToKjv(Revelation, 12, 18));
        Assert.Equal((13, 1), System("NRSV").ToKjv(Revelation, 12, 19));
        Assert.Equal((12, 18), System("NRSV").FromKjv(Revelation, 13, 1));
        Assert.Equal((12, 17), System("NRSV").ToKjv(Revelation, 12, 17)); // before the rule: as it is
    }

    [Fact]
    public void Synodal_TheHeadingOfAPsalmIsVerse1_AndTheVersesAfterItAreOneLess()
    {
        var synodal = System("Synodal");
        Assert.Equal((3, 0), synodal.ToKjv(Psalms, 3, 1)); // the heading, which KJV does not count
        Assert.Equal((3, 1), synodal.ToKjv(Psalms, 3, 2));
        Assert.Equal((3, 8), synodal.ToKjv(Psalms, 3, 9));
        Assert.Equal((3, 2), synodal.FromKjv(Psalms, 3, 1));
        Assert.Equal((3, 9), synodal.FromKjv(Psalms, 3, 8));
    }

    [Fact]
    public void Vulg_AVerseOfNumbersIsInTheChapterBefore()
    {
        // the rule 4 13 1 -> 12 16 and 4 13 2 -> 13 1
        Assert.Equal((12, 16), System("Vulg").ToKjv(Numbers, 13, 1));
        Assert.Equal((13, 1), System("Vulg").ToKjv(Numbers, 13, 2));
        Assert.Equal((13, 2), System("Vulg").FromKjv(Numbers, 13, 1));
    }

    [Fact]
    public void Segond_Psalm3Verse2IsVerse1()
    {
        Assert.Equal((3, 1), System("Segond").ToKjv(Psalms, 3, 2));
        Assert.Equal((3, 2), System("Segond").FromKjv(Psalms, 3, 1));
    }

    [Fact]
    public void AVerseThatNoRuleIsFor_KeepsItsNumber()
    {
        Assert.Equal((1, 1), System("Synodal").ToKjv(1, 1, 1));
        Assert.Equal((23, 5), System("Segond").FromKjv(40, 23, 5));
    }

    // ---- no rules of SWORD: those of Paratext for the versifications that follow Original (the Hebrew text) -------

    const int Genesis = 1, Exodus = 2, Joel = 29, Malachi = 39;

    [Theory]
    [InlineData("MT"), InlineData("Leningrad"), InlineData("German"), InlineData("Luther"), InlineData("Catholic"), InlineData("Catholic2")]
    public void TheVersificationsThatFollowOriginal_AreMappedToEnglish(string name)
    {
        var system = System(name);
        Assert.True(system.FollowsOriginal);
        Assert.False(system.HasMappingRules);
        Assert.Equal((31, 55), system.ToKjv(Genesis, 32, 1));  // the last verse of Genesis 31 in English is the first of 32
        Assert.Equal((32, 1), system.ToKjv(Genesis, 32, 2));
        Assert.Equal((32, 2), system.FromKjv(Genesis, 32, 1));
        Assert.Equal((32, 1), system.FromKjv(Genesis, 31, 55));
    }

    [Fact]
    public void Exodus8_FourVersesAreInTheChapterBefore()
    {
        var german = System("German");
        Assert.Equal((8, 1), german.ToKjv(Exodus, 7, 26));
        Assert.Equal((8, 4), german.ToKjv(Exodus, 7, 29));
        Assert.Equal((8, 5), german.ToKjv(Exodus, 8, 1));
        Assert.Equal((7, 26), german.FromKjv(Exodus, 8, 1));
        Assert.Equal((8, 28), german.FromKjv(Exodus, 8, 32));
    }

    [Fact]
    public void JoelAndMalachi_HaveAChapterMore_InOriginal()
    {
        var mt = System("MT");
        Assert.Equal((2, 28), mt.ToKjv(Joel, 3, 1));
        Assert.Equal((3, 1), mt.ToKjv(Joel, 4, 1));
        Assert.Equal((3, 21), mt.ToKjv(Joel, 4, 21));
        Assert.Equal((4, 1), mt.ToKjv(Malachi, 3, 19));
        Assert.Equal((4, 6), mt.ToKjv(Malachi, 3, 24));
        Assert.Equal((4, 1), mt.FromKjv(Joel, 3, 1));
    }

    [Fact]
    public void MTAndGerman_AreMappedAsOneAnother()
    {
        // Both follow Original: what is mapped to KJV and back is where it was.
        foreach (var (book, chapter, verse) in new[] { (Genesis, 32, 1), (Exodus, 7, 27), (Joel, 4, 5), (Psalms, 3, 1), (Psalms, 51, 3) })
        {
            var kjv = System("German").ToKjv(book, chapter, verse);
            Assert.Equal(System("MT").ToKjv(book, chapter, verse), kjv);
            Assert.Equal((chapter, verse), System("German").FromKjv(book, kjv.Chapter, kjv.Verse));
        }
    }

    [Fact]
    public void Psalm51_TheHeadingIsTwoVersesInOriginal()
    {
        var german = System("German");
        Assert.Equal((51, 0), german.ToKjv(Psalms, 51, 1)); // both are what English has as its heading
        Assert.Equal((51, 0), german.ToKjv(Psalms, 51, 2));
        Assert.Equal((51, 1), german.ToKjv(Psalms, 51, 3));
        Assert.Equal((51, 3), german.FromKjv(Psalms, 51, 1));
    }

    [Fact]
    public void TheRulesOfSwordAndOfParatext_WorkTogether()
    {
        // Synodal (rules of SWORD) to German (rules of Paratext): both heading are verse 1, whatever KJV thinks.
        var (chapter, verse) = System("Synodal").ToKjv(Psalms, 3, 1);
        Assert.Equal((3, 0), (chapter, verse));
        Assert.Equal((3, 1), System("German").FromKjv(Psalms, chapter, verse));
        Assert.Equal((3, 9), System("German").FromKjv(Psalms, 3, System("Synodal").ToKjv(Psalms, 3, 9).Verse));
    }

    // ---- the headings of the Psalms, as the Hebrew versifications count them -----------------------------------

    [Fact]
    public void German_TheHeadingIsVerse1()
    {
        var german = System("German");
        Assert.False(german.HasMappingRules);
        Assert.Equal((3, 0), german.ToKjv(Psalms, 3, 1));
        Assert.Equal((3, 1), german.ToKjv(Psalms, 3, 2));
        Assert.Equal((3, 2), german.FromKjv(Psalms, 3, 1));
        Assert.Equal((3, 1), german.FromKjv(Psalms, 3, 0)); // the heading of KJV is verse 1 of German
    }

    [Fact]
    public void AVersificationWithoutRulesAndNotTheHeadingPattern_IsNotMapped()
    {
        // The Greek numbering of the Psalms (138 of them differ) is no pattern of headings.
        Assert.Equal((10, 5), System("LXX").ToKjv(Psalms, 10, 5));
        Assert.Equal((10, 5), System("LXX").FromKjv(Psalms, 10, 5));
    }

    [Fact]
    public void ARuleBookThatTheTablesOrderDifferently_IsFound()
    {
        // Psalms are the 23rd book of the Synodal canon, and their rules are for the book number 19.
        Assert.Equal("Ps", System("Synodal").Books[22].OsisId);
        Assert.Equal(Psalms, System("Synodal").Books[22].Number);
    }
}
