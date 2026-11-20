using GameChecklist.Core.Services;

namespace GameChecklist.Core.Tests;

public sealed class BulkInputParserTests
{
    [Fact]
    public void ParseBulk_ParsesItemsCountersMissableBracketsNotesLinksAndSubTasks()
    {
        const string input = """
            ---
            - [ ] Thu thập Golden Seed [2/5] | Dưới gốc cây vàng nhỏ
            - [x] [Hạ Margit](https://eldenring.wiki.fextralife.com/Margit) (1/1)
            - [ ] Chuỗi nhiệm vụ Blaidd [missable]
              - [x] Nói chuyện với Kalé
            	- [ ] Búng tay ở Mistwood Ruins
            1. Castle Morne Boss https://eldenring.wiki.fextralife.com/Leonine
            * Irina Letter [dễ bỏ lỡ]
            """;

        var result = BulkInputParser.ParseBulk(input);

        Assert.False(result.HasExplicitHeaders);
        Assert.Equal(1, result.CategoryCount);
        Assert.Equal(5, result.ItemCount);
        Assert.Equal(2, result.SubTaskCount);

        var items = result.Groups[0].Items;
        Assert.Null(result.Groups[0].CategoryName);
        Assert.Equal(5, items.Count);

        var seed = items[0];
        Assert.Equal("1. Thu thập Golden Seed", seed.Title);
        Assert.False(seed.IsCompleted);
        Assert.Equal(2, seed.CurrentCount);
        Assert.Equal(5, seed.TargetCount);
        Assert.Equal("Dưới gốc cây vàng nhỏ", seed.Note);
        Assert.Empty(seed.Tags);

        var margit = items[1];
        Assert.Equal("2. Hạ Margit", margit.Title);
        Assert.True(margit.IsCompleted);
        Assert.Equal(1, margit.CurrentCount);
        Assert.Equal(1, margit.TargetCount);
        Assert.Equal("https://eldenring.wiki.fextralife.com/Margit", margit.WikiUrl);

        var blaidd = items[2];
        Assert.Equal("3. Chuỗi nhiệm vụ Blaidd", blaidd.Title);
        Assert.True(blaidd.IsMissable);
        Assert.False(blaidd.IsCompleted);
        Assert.Equal(2, blaidd.SubTasks.Count);
        Assert.True(blaidd.SubTasks[0].IsCompleted);
        Assert.Equal("1. Nói chuyện với Kalé", blaidd.SubTasks[0].Title);
        Assert.False(blaidd.SubTasks[1].IsCompleted);
        Assert.Equal("2. Búng tay ở Mistwood Ruins", blaidd.SubTasks[1].Title);

        Assert.Equal("4. Castle Morne Boss", items[3].Title);
        Assert.Equal("https://eldenring.wiki.fextralife.com/Leonine", items[3].WikiUrl);
        Assert.Equal("5. Irina Letter", items[4].Title);
        Assert.True(items[4].IsMissable);
    }

    [Fact]
    public void ParseBulk_PreservesLiteralHashAndDoesNotCreateCategoriesOrHashtags()
    {
        const string input = """
            ## Not a category
            - [ ] Quest #1 #missable #boss
            """;

        var result = BulkInputParser.ParseBulk(input);

        Assert.False(result.HasExplicitHeaders);
        Assert.Single(result.Groups);
        Assert.Null(result.Groups[0].CategoryName);
        Assert.Equal(2, result.ItemCount);

        Assert.Equal("1. ## Not a category", result.Groups[0].Items[0].Title);
        Assert.Equal("2. Quest #1 #missable #boss", result.Groups[0].Items[1].Title);
        Assert.False(result.Groups[0].Items[1].IsMissable);
        Assert.Empty(result.Groups[0].Items[1].Tags);
    }

    [Fact]
    public void ParseBulk_WithStartNumberAndMessyPrefixes_NumbersSequentiallyWithoutDuplicates()
    {
        const string input = """
            - [ ] 15. Margit
            99. [x] Godrick
            """;

        var result = BulkInputParser.ParseBulk(input, startNumber: 4);

        Assert.Equal(2, result.ItemCount);
        Assert.Equal("4. Margit", result.Groups[0].Items[0].Title);
        Assert.False(result.Groups[0].Items[0].IsCompleted);
        Assert.Equal("5. Godrick", result.Groups[0].Items[1].Title);
        Assert.True(result.Groups[0].Items[1].IsCompleted);
    }

    [Fact]
    public void ParseBulk_ProducesSingleGroupWithTargetOnlyCounter()
    {
        const string input = """
            Plain line one
            - [ ] Plain line two [x5]
            """;

        var result = BulkInputParser.ParseBulk(input);

        Assert.False(result.HasExplicitHeaders);
        Assert.Single(result.Groups);
        Assert.Null(result.Groups[0].CategoryName);
        Assert.Equal(2, result.ItemCount);
        Assert.Equal(0, result.Groups[0].Items[1].CurrentCount);
        Assert.Equal(5, result.Groups[0].Items[1].TargetCount);
    }

    [Fact]
    public void ParseBulk_WhenCheckedItemHasCounter_SetsCurrentEqualToTarget()
    {
        var item = BulkInputParser.ParseSingleLine("- [x] Memory Stones [1/8]");

        Assert.NotNull(item);
        Assert.True(item.IsCompleted);
        Assert.Equal(8, item.CurrentCount);
        Assert.Equal(8, item.TargetCount);
    }

    [Fact]
    public void ParseBulk_WhenAllIndentedSubTasksCompleted_MarksParentCompleted()
    {
        const string input = """
            - [ ] Short quest
              - [x] Step 1
              - [X] Step 2
            """;

        var result = BulkInputParser.ParseBulk(input);

        Assert.Single(result.Groups[0].Items);
        Assert.True(result.Groups[0].Items[0].IsCompleted);
    }

    [Fact]
    public void ParseSingleLine_BlankOrDivider_ReturnsNull()
    {
        Assert.Null(BulkInputParser.ParseSingleLine("   "));
        Assert.Null(BulkInputParser.ParseSingleLine("---"));
    }
}
