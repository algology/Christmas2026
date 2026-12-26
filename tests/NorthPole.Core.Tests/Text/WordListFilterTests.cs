using NorthPole.Core.Text;

namespace NorthPole.Core.Tests.Text;

public class WordListFilterTests
{
    [Fact]
    public void EmptyList_NeverBlocks()
    {
        Assert.False(WordListFilter.ContainsBlocked("damn", null));
        Assert.False(WordListFilter.ContainsBlocked("damn", []));
        Assert.False(WordListFilter.ContainsBlocked("damn", ["", "  "]));
    }

    [Fact]
    public void WholeWord_CaseInsensitive()
    {
        var words = new[] { "damn" };
        Assert.True(WordListFilter.ContainsBlocked("Damn!", words));
        Assert.True(WordListFilter.ContainsBlocked("oh damn it", words));
        Assert.False(WordListFilter.ContainsBlocked("damnation", words));
        Assert.False(WordListFilter.ContainsBlocked("Merry Christmas", words));
    }

    [Fact]
    public void ParseList_SplitsLinesAndCommas()
    {
        var list = WordListFilter.ParseList("damn\nHeck, crud\n");
        Assert.Equal(["damn", "heck", "crud"], list);
    }

    [Fact]
    public void ParseList_DropsTinyOrHugeTokens()
    {
        Assert.Empty(WordListFilter.ParseList("a\n" + new string('x', 40)));
    }
}
