using System;
using TextEditor.Core.Services;
using Xunit;

namespace TextEditor.Tests.Services;

public sealed class TitleGeneratorTests
{
    [Fact]
    public void EmptyBase_ReturnsDefault()
    {
        var result = TitleGenerator.GenerateUnique("", Array.Empty<string>());
        Assert.Equal("Без названия", result);
    }

    [Fact]
    public void WhitespaceBase_ReturnsDefault()
    {
        var result = TitleGenerator.GenerateUnique("   ", Array.Empty<string>());
        Assert.Equal("Без названия", result);
    }

    [Fact]
    public void BaseFree_ReturnsBaseAsIs()
    {
        var result = TitleGenerator.GenerateUnique("Отчёт", new[] { "Другое" });
        Assert.Equal("Отчёт", result);
    }

    [Fact]
    public void BaseTaken_ReturnsSuffix2()
    {
        var result = TitleGenerator.GenerateUnique("Отчёт", new[] { "Отчёт" });
        Assert.Equal("Отчёт 2", result);
    }

    [Fact]
    public void Suffix2Taken_ReturnsSuffix3()
    {
        var result = TitleGenerator.GenerateUnique("Отчёт", new[] { "Отчёт", "Отчёт 2" });
        Assert.Equal("Отчёт 3", result);
    }

    [Fact]
    public void Suffix2Free_BaseTaken_ReturnsSuffix2()
    {
        // Дырка в нумерации переиспользуется
        var result = TitleGenerator.GenerateUnique("Отчёт", new[] { "Отчёт", "Отчёт 3" });
        Assert.Equal("Отчёт 2", result);
    }

    [Fact]
    public void CaseInsensitive_BaseTaken()
    {
        var result = TitleGenerator.GenerateUnique("Report", new[] { "REPORT" });
        Assert.Equal("Report 2", result);
    }

    [Fact]
    public void WhitespaceAroundExisting_Trimmed()
    {
        var result = TitleGenerator.GenerateUnique("Report", new[] { "  Report  " });
        Assert.Equal("Report 2", result);
    }

    [Fact]
    public void LongBase_TruncatedTo194()
    {
        var longTitle = new string('a', 500);
        var result = TitleGenerator.GenerateUnique(longTitle, Array.Empty<string>());
        Assert.True(result.Length <= 194);
        Assert.Equal(194, result.Length);
    }

    [Fact]
    public void LongBaseTaken_SuffixFitsWithin200()
    {
        var baseName = new string('a', 194);
        var result = TitleGenerator.GenerateUnique(baseName, new[] { baseName });
        Assert.True(result.Length <= 200);
        Assert.EndsWith(" 2", result);
    }

    [Fact]
    public void ManyExisting_ReturnsNextFree()
    {
        var existing = Enumerable.Range(0, 100)
            .Select(i => i == 0 ? "Отчёт" : $"Отчёт {i + 1}")
            .ToArray();
        var result = TitleGenerator.GenerateUnique("Отчёт", existing);
        Assert.Equal("Отчёт 101", result);
    }

    [Fact]
    public void NullBase_ReturnsDefault()
    {
        var result = TitleGenerator.GenerateUnique(null!, Array.Empty<string>());
        Assert.Equal("Без названия", result);
    }
}
