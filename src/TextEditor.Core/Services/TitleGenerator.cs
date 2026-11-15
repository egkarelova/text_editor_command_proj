using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TextEditor.Core.Services;

public static class TitleGenerator
{
    private const int MaxTitleLength = 200;
    private const int MaxSuffixAttempts = 1000;
    private const string DefaultBase = "Без названия";

    public static string GenerateUnique(string baseTitle, IEnumerable<string> existingTitles)
    {
        var baseName = Normalize(baseTitle, MaxTitleLength - 6);
        var set = new HashSet<string>(existingTitles, StringComparer.OrdinalIgnoreCase);

        if (!set.Contains(baseName))
            return baseName;

        for (int i = 2; i < MaxSuffixAttempts; i++)
        {
            var candidate = $"{baseName} {i}";
            if (candidate.Length <= MaxTitleLength && !set.Contains(candidate))
                return candidate;
        }

        var suffix = $" {Guid.NewGuid():N}";
        var maxBase = MaxTitleLength - suffix.Length;
        var truncated = baseName.Length > maxBase ? baseName[..maxBase] : baseName;
        return truncated + suffix;
    }

    private static string Normalize(string title, int maxLen)
    {
        if (string.IsNullOrWhiteSpace(title))
            return DefaultBase;

        title = title.Trim();

        if (title.Length > maxLen)
            title = title[..maxLen].TrimEnd();

        return title;
    }
}
