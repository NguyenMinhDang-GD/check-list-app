using System.Text.RegularExpressions;
using GameChecklist.Core.Models;

namespace GameChecklist.Core.Services;

public sealed record ParsedCategoryGroup(string? CategoryName, List<ChecklistItemModel> Items);

public sealed record BulkParseResult(
    List<ParsedCategoryGroup> Groups,
    int CategoryCount,
    int ItemCount,
    int SubTaskCount,
    bool HasExplicitHeaders);

/// <summary>
/// Parses single-line quick-add text and multi-line Markdown/wiki checklists into structured models.
/// </summary>
public static partial class BulkInputParser
{
    [GeneratedRegex(@"^\s*#{1,3}\s+(.+?)\s*$")]
    private static partial Regex HeadingRegex();

    [GeneratedRegex(@"^\s*(?:[-*_]{3,})\s*$")]
    private static partial Regex DividerRegex();

    [GeneratedRegex(@"^\s*(?:[-*•]\s*)?\[([ xX])\]\s*(.*)$")]
    private static partial Regex CheckboxPrefixRegex();

    [GeneratedRegex(@"^\s*(?:[-*•]|\d+[.)])\s+(.*)$")]
    private static partial Regex BulletOrNumberPrefixRegex();

    [GeneratedRegex(@"\[([^\]]+)\]\((https?://[^\s\)]+)\)")]
    private static partial Regex MarkdownLinkRegex();

    [GeneratedRegex(@"(?<!\S)(https?://\S+)")]
    private static partial Regex BareUrlRegex();

    [GeneratedRegex(@"[\[(](\d+)\s*/\s*(\d+)[\])]")]
    private static partial Regex FractionCounterRegex();

    [GeneratedRegex(@"[\[(]x(\d+)[\])]", RegexOptions.IgnoreCase)]
    private static partial Regex TargetOnlyCounterRegex();

    [GeneratedRegex(@"(?i)(?:(?<!\S)#missable\b|\[missable\]|\[dễ bỏ lỡ\]|\[de bo lo\])")]
    private static partial Regex MissableTokenRegex();

    [GeneratedRegex(@"(?<!\S)#([\p{L}\p{N}_-]+)")]
    private static partial Regex HashtagRegex();

    [GeneratedRegex(@"\s{2,}")]
    private static partial Regex MultiSpaceRegex();

    public static ChecklistItemModel? ParseSingleLine(string? line)
    {
        if (string.IsNullOrWhiteSpace(line))
        {
            return null;
        }

        var trimmed = line.Replace("\r", string.Empty).Replace("\n", " ").Trim();
        if (DividerRegex().IsMatch(trimmed))
        {
            return null;
        }

        return ParseTopLevelItem(trimmed);
    }

    public static BulkParseResult ParseBulk(string? rawText)
    {
        if (string.IsNullOrWhiteSpace(rawText))
        {
            return new BulkParseResult([], 0, 0, 0, false);
        }

        var normalized = rawText.Replace("\r\n", "\n").Replace('\r', '\n');
        var lines = normalized.Split('\n');

        var groups = new List<ParsedCategoryGroup>();
        ParsedCategoryGroup? currentGroup = null;
        ChecklistItemModel? lastItem = null;
        var hasExplicitHeaders = false;

        foreach (var rawLine in lines)
        {
            if (string.IsNullOrWhiteSpace(rawLine) || DividerRegex().IsMatch(rawLine))
            {
                continue;
            }

            var headingMatch = HeadingRegex().Match(rawLine);
            if (headingMatch.Success)
            {
                var categoryName = headingMatch.Groups[1].Value.Trim();
                if (!string.IsNullOrEmpty(categoryName))
                {
                    currentGroup = new ParsedCategoryGroup(categoryName, []);
                    groups.Add(currentGroup);
                    lastItem = null;
                    hasExplicitHeaders = true;
                }
                continue;
            }

            var isIndented = rawLine.Length > 0 && (rawLine[0] == '\t' || rawLine.StartsWith("  ", StringComparison.Ordinal));
            if (isIndented && lastItem is not null)
            {
                var subTask = ParseSubTask(rawLine);
                if (subTask is not null)
                {
                    lastItem.SubTasks.Add(subTask);
                    ProgressCalculator.SyncItemFromSubTasks(lastItem);
                    continue;
                }
            }

            var item = ParseTopLevelItem(rawLine);
            if (item is null)
            {
                continue;
            }

            if (currentGroup is null)
            {
                currentGroup = new ParsedCategoryGroup(null, []);
                groups.Add(currentGroup);
            }

            currentGroup.Items.Add(item);
            lastItem = item;
        }

        // Remove empty header-only groups if they had zero items? Keep them only if they actually had a header and user might expect it, or keep non-empty groups?
        // Keeping non-empty groups avoids stray empty categories, unless all groups have items. Let's keep groups with Items.Count > 0 or explicit header.
        var validGroups = groups.Where(g => g.Items.Count > 0 || g.CategoryName is not null).ToList();
        var itemCount = validGroups.Sum(g => g.Items.Count);
        var subTaskCount = validGroups.Sum(g => g.Items.Sum(i => i.SubTasks.Count));

        return new BulkParseResult(
            validGroups,
            validGroups.Count,
            itemCount,
            subTaskCount,
            hasExplicitHeaders);
    }

    private static SubTaskModel? ParseSubTask(string rawLine)
    {
        var (isCompleted, body) = StripLeadingPrefix(rawLine.Trim());
        var title = MultiSpaceRegex().Replace(body, " ").Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            return null;
        }

        return new SubTaskModel
        {
            Title = title,
            IsCompleted = isCompleted
        };
    }

    private static ChecklistItemModel? ParseTopLevelItem(string rawLine)
    {
        var (isCompleted, body) = StripLeadingPrefix(rawLine.Trim());
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        var wikiUrl = string.Empty;

        // 1. Extract first Markdown link [Label](https://...)
        body = MarkdownLinkRegex().Replace(body, match =>
        {
            var label = match.Groups[1].Value.Trim();
            var url = match.Groups[2].Value.Trim();
            if (string.IsNullOrEmpty(wikiUrl) && UrlValidator.IsSafeHttpUrl(url))
            {
                wikiUrl = url;
            }
            return label;
        });

        // 2. Split inline note on '|'
        var note = string.Empty;
        var pipeIndex = body.IndexOf('|');
        if (pipeIndex >= 0)
        {
            note = body[(pipeIndex + 1)..].Trim();
            body = body[..pipeIndex].Trim();
        }

        // 3. Extract bare URL from main body (and strip it from title)
        body = BareUrlRegex().Replace(body, match =>
        {
            var url = match.Groups[1].Value.TrimEnd('.', ',', ';');
            if (string.IsNullOrEmpty(wikiUrl) && UrlValidator.IsSafeHttpUrl(url))
            {
                wikiUrl = url;
            }
            return string.Empty;
        });

        // If no WikiUrl yet, inspect note for a bare URL without removing note text
        if (string.IsNullOrEmpty(wikiUrl) && !string.IsNullOrEmpty(note))
        {
            var noteUrlMatch = BareUrlRegex().Match(note);
            if (noteUrlMatch.Success)
            {
                var candidate = noteUrlMatch.Groups[1].Value.TrimEnd('.', ',', ';');
                if (UrlValidator.IsSafeHttpUrl(candidate))
                {
                    wikiUrl = candidate;
                }
            }
        }

        // 4. Extract counter [cur/target] or [xTarget]
        var currentCount = 0;
        var targetCount = 0;
        var counterFound = false;

        body = FractionCounterRegex().Replace(body, match =>
        {
            if (counterFound)
            {
                return match.Value;
            }

            if (int.TryParse(match.Groups[1].Value, out var cur) &&
                int.TryParse(match.Groups[2].Value, out var target) &&
                target > 0)
            {
                counterFound = true;
                targetCount = target;
                currentCount = Math.Clamp(cur, 0, target);
                return string.Empty;
            }

            return match.Value;
        });

        if (!counterFound)
        {
            body = TargetOnlyCounterRegex().Replace(body, match =>
            {
                if (counterFound)
                {
                    return match.Value;
                }

                if (int.TryParse(match.Groups[1].Value, out var target) && target > 0)
                {
                    counterFound = true;
                    targetCount = target;
                    currentCount = 0;
                    return string.Empty;
                }

                return match.Value;
            });
        }

        // 5. Extract missable flags
        var isMissable = false;
        body = MissableTokenRegex().Replace(body, _ =>
        {
            isMissable = true;
            return string.Empty;
        });

        // 6. Extract remaining #tags
        var tags = new List<string>();
        var seenTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        body = HashtagRegex().Replace(body, match =>
        {
            var tag = match.Groups[1].Value.Trim();
            if (!string.IsNullOrEmpty(tag) && seenTags.Add(tag))
            {
                tags.Add(tag);
            }
            return string.Empty;
        });

        var title = MultiSpaceRegex().Replace(body, " ").Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            return null;
        }

        if (targetCount > 0)
        {
            if (isCompleted)
            {
                currentCount = targetCount;
            }
            else if (currentCount >= targetCount)
            {
                isCompleted = true;
            }
        }

        return new ChecklistItemModel
        {
            Title = title,
            IsCompleted = isCompleted,
            CurrentCount = currentCount,
            TargetCount = targetCount,
            Note = note,
            WikiUrl = wikiUrl,
            IsMissable = isMissable,
            Tags = tags
        };
    }

    private static (bool IsCompleted, string Body) StripLeadingPrefix(string line)
    {
        var cbMatch = CheckboxPrefixRegex().Match(line);
        if (cbMatch.Success)
        {
            var isDone = cbMatch.Groups[1].Value.Equals("x", StringComparison.OrdinalIgnoreCase);
            return (isDone, cbMatch.Groups[2].Value);
        }

        var bulletMatch = BulletOrNumberPrefixRegex().Match(line);
        if (bulletMatch.Success)
        {
            return (false, bulletMatch.Groups[1].Value);
        }

        return (false, line);
    }
}
