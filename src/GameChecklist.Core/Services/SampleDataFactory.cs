using GameChecklist.Core.Models;

namespace GameChecklist.Core.Services;

/// <summary>
/// Creates an optional sample 100% completion checklist for first-time exploration.
/// </summary>
public static class SampleDataFactory
{
    public static GameChecklistModel CreateSampleGame(string language)
    {
        var isEnglish = string.Equals(language, "en", StringComparison.OrdinalIgnoreCase);

        if (isEnglish)
        {
            return new GameChecklistModel
            {
                Name = "Elden Ring (Sample)",
                Categories =
                [
                    new CategoryModel
                    {
                        Name = "Limgrave — Early Progress",
                        Items =
                        [
                            new ChecklistItemModel
                            {
                                Title = "Activate Gatefront Site of Grace & obtain Torrent",
                                IsCompleted = true,
                                Note = "Rest at 3 surface Sites of Grace first.",
                                Tags = ["story"]
                            },
                            new ChecklistItemModel
                            {
                                Title = "Collect Golden Seeds in Limgrave",
                                CurrentCount = 2,
                                TargetCount = 5,
                                Note = "Found beneath small glowing Erdtree saplings.",
                                WikiUrl = "https://eldenring.wiki.fextralife.com/Golden+Seed",
                                Tags = ["upgrade"]
                            },
                            new ChecklistItemModel
                            {
                                Title = "Defeat Margit, the Fell Omen",
                                Note = "Consider buying Margit's Shackle from Patches.",
                                WikiUrl = "https://eldenring.wiki.fextralife.com/Margit,+the+Fell+Omen",
                                Tags = ["boss"]
                            }
                        ]
                    },
                    new CategoryModel
                    {
                        Name = "Quests & Missables",
                        Items =
                        [
                            new ChecklistItemModel
                            {
                                Title = "Blaidd's Questline (Mistwood -> Forlorn Hound Evergaol)",
                                IsMissable = true,
                                Note = "Talk to Kalé about the howling in Mistwood before progressing too far.",
                                Tags = ["quest"],
                                SubTasks =
                                [
                                    new SubTaskModel { Title = "Get Finger Snap gesture from Merchant Kalé", IsCompleted = true },
                                    new SubTaskModel { Title = "Snap below Mistwood Ruins to summon Blaidd" },
                                    new SubTaskModel { Title = "Defeat Bloodhound Knight Darriwil together" }
                                ]
                            },
                            new ChecklistItemModel
                            {
                                Title = "Meet White Mask Varré before entering Altus Plateau",
                                IsMissable = true,
                                Tags = ["quest"]
                            }
                        ]
                    }
                ]
            };
        }

        return new GameChecklistModel
        {
            Name = "Elden Ring (Mẫu)",
            Categories =
            [
                new CategoryModel
                {
                    Name = "Limgrave — Khởi đầu",
                    Items =
                    [
                        new ChecklistItemModel
                        {
                            Title = "Mở Site of Grace Gatefront & nhận ngựa Torrent",
                            IsCompleted = true,
                            Note = "Nghỉ tại 3 Site of Grace trên mặt đất trước.",
                            Tags = ["story"]
                        },
                        new ChecklistItemModel
                        {
                            Title = "Thu thập Golden Seed tại Limgrave",
                            CurrentCount = 2,
                            TargetCount = 5,
                            Note = "Tìm dưới các cây vàng nhỏ phát sáng.",
                            WikiUrl = "https://eldenring.wiki.fextralife.com/Golden+Seed",
                            Tags = ["nâng-cấp"]
                        },
                        new ChecklistItemModel
                        {
                            Title = "Hạ gục Margit, the Fell Omen",
                            Note = "Có thể mua Margit's Shackle từ Patches cho dễ đánh.",
                            WikiUrl = "https://eldenring.wiki.fextralife.com/Margit,+the+Fell+Omen",
                            Tags = ["boss"]
                        }
                    ]
                },
                new CategoryModel
                {
                    Name = "Quest & Mục dễ bỏ lỡ",
                    Items =
                    [
                        new ChecklistItemModel
                        {
                            Title = "Chuỗi nhiệm vụ Blaidd (Mistwood -> Forlorn Hound Evergaol)",
                            IsMissable = true,
                            Note = "Hỏi Kalé về tiếng sói hú ở rừng Mistwood trước khi đi quá xa.",
                            Tags = ["quest"],
                            SubTasks =
                            [
                                new SubTaskModel { Title = "Nhận cử chỉ Finger Snap từ thương nhân Kalé", IsCompleted = true },
                                new SubTaskModel { Title = "Búng tay ở tàn tích Mistwood gọi Blaidd" },
                                new SubTaskModel { Title = "Cùng Blaidd hạ Bloodhound Knight Darriwil" }
                            ]
                        },
                        new ChecklistItemModel
                        {
                            Title = "Nói chuyện với White Mask Varré trước khi lên Altus Plateau",
                            IsMissable = true,
                            Tags = ["quest"]
                        }
                    ]
                }
            ]
        };
    }
}
