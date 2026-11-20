using GameChecklist.Core.Services;

namespace GameChecklist.Core.Tests;

public sealed class BulkInputParserTests
{
    [Fact]
    public void ParseBulk_ParsesHeadingsItemsCountersTagsMissableNotesAndSubTasks()
    {
        const string input = """
            ## Limgrave
            ---
            - [ ] Thu thập Golden Seed [2/5] #upgrade #limgrave | Dưới gốc cây vàng nhỏ
            - [x] [Hạ Margit](https://eldenring.wiki.fextralife.com/Margit) (1/1)
            - [ ] Chuỗi nhiệm vụ Blaidd #missable #quest
              - [x] Nói chuyện với Kalé
            	- [ ] Búng tay ở Mistwood Ruins

            ### Weeping Peninsula
            1. Castle Morne Boss https://eldenring.wiki.fextralife.com/Leonine
            * Irina Letter [dễ bỏ lỡ] #sưu-tầm
            """;

        var result = BulkInputParser.ParseBulk(input);

        Assert.True(result.HasExplicitHeaders);
        Assert.Equal(2, result.CategoryCount);
        Assert.Equal(5, result.ItemCount);
        Assert.Equal(2, result.SubTaskCount);

        var limgrave = result.Groups[0];
        Assert.Equal("Limgrave", limgrave.CategoryName);
        Assert.Equal(3, limgrave.Items.Count);

        var seed = limgrave.Items[0];
        Assert.Equal("Thu thập Golden Seed", seed.Title);
        Assert.False(seed.IsCompleted);
        Assert.Equal(2, seed.CurrentCount);
        Assert.Equal(5, seed.TargetCount);
        Assert.Equal("Dưới gốc cây vàng nhỏ", seed.Note);
        Assert.Equal(["upgrade", "limgrave"], seed.Tags);

        var margit = limgrave.Items[1];
        Assert.Equal("Hạ Margit", margit.Title);
        Assert.True(margit.IsCompleted);
        Assert.Equal(1, margit.CurrentCount);
        Assert.Equal(1, margit.TargetCount);
        Assert.Equal("https://eldenring.wiki.fextralife.com/Margit", margit.WikiUrl);

        var blaidd = limgrave.Items[2];
        Assert.Equal("Chuỗi nhiệm vụ Blaidd", blaidd.Title);
        Assert.True(blaidd.IsMissable);
        Assert.Equal(["quest"], blaidd.Tags);
        Assert.False(blaidd.IsCompleted);
        Assert.Equal(2, blaidd.SubTasks.Count);
        Assert.True(blaidd.SubTasks[0].IsCompleted);
        Assert.Equal("Nói chuyện với Kalé", blaidd.SubTasks[0].Title);
        Assert.False(blaidd.SubTasks[1].IsCompleted);
        Assert.Equal("Búng tay ở Mistwood Ruins", blaidd.SubTasks[1].Title);

        var weeping = result.Groups[1];
        Assert.Equal("Weeping Peninsula", weeping.CategoryName);
        Assert.Equal("Castle Morne Boss", weeping.Items[0].Title);
        Assert.Equal("https://eldenring.wiki.fextralife.com/Leonine", weeping.Items[0].WikiUrl);
        Assert.Equal("Irina Letter", weeping.Items[1].Title);
        Assert.True(weeping.Items[1].IsMissable);
        Assert.Equal(["sưu-tầm"], weeping.Items[1].Tags);
    }

    [Fact]
    public void ParseBulk_WithoutHeaders_ProducesSingleGroupWithNullCategoryName()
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
