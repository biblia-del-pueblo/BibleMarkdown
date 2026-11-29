using System.Text.RegularExpressions;
using Xunit;

namespace BibleMarkdown.Tests;

/// <summary>Search and replace in the verses of a book (WordIndex.ReplaceInVerses): only the text of the verses changes.</summary>
public sealed class ReplaceInVersesTests
{
    const string Book = "# 1\n## The light\n@1 In the beginning God^a^ created the heavens.\n@2 God said the word.\n^a^[**1:1** the footnote]\n\n# 2\n@1 The end.\n";

    [Fact]
    public void ReplacesInVerses_NotInTitlesOrFootnotes()
    {
        var result = WordIndex.ReplaceInVerses(Book, new Regex("the", RegexOptions.IgnoreCase), "THE", out int count);
        Assert.Equal(4, count);
        Assert.Contains("## The light", result);
        Assert.Contains("[**1:1** the footnote]", result);
        Assert.Contains("@1 In THE beginning God^a^ created THE heavens.", result);
        Assert.Contains("@1 THE end.", result);
    }

    [Fact]
    public void RegexGroups_AreUsed()
    {
        var result = WordIndex.ReplaceInVerses(Book, new Regex(@"(\w+) said"), "$1 spoke", out int count);
        Assert.Equal(1, count);
        Assert.Contains("@2 God spoke the word.", result);
    }

    [Fact]
    public void NoMatch_ChangesNothing()
    {
        Assert.Equal(Book, WordIndex.ReplaceInVerses(Book, new Regex("xyz"), "a", out int count));
        Assert.Equal(0, count);
    }

    [Fact]
    public void OneVerse_OnlyThatVerseChanges()
    {
        var result = WordIndex.ReplaceInVerses(Book, new Regex("the", RegexOptions.IgnoreCase), "THE", (1, 2), out int count);
        Assert.Equal(1, count);
        Assert.Contains("@2 God said THE word.", result);
        Assert.Contains("@1 In the beginning", result); // verse 1 of the same chapter
        Assert.Contains("@1 The end.", result);          // verse 1 of the other chapter
    }
}
