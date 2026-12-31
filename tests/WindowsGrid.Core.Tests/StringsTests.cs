using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text.RegularExpressions;
using WindowsGrid.Core;

namespace WindowsGrid.Core.Tests;

public class StringsTests
{
    private static readonly string[] Names = [.. typeof(Strings)
        .GetProperties(BindingFlags.Public | BindingFlags.Static)
        .Where(p => p.PropertyType == typeof(string)).Select(p => p.Name).Order()];

    public static TheoryData<string> Codes => [.. Strings.Languages.Select(l => l.Code)];

    [Theory]
    [MemberData(nameof(Codes))]
    public void Every_language_has_every_text(string code)
    {
        var english = Read(CultureInfo.InvariantCulture);
        // English is the neutral language, so it has no resources of its own.
        var texts = code == "en" ? english : Read(CultureInfo.GetCultureInfo(code));
        Assert.Equal(Names, texts.Keys.Order());
        foreach (var (name, text) in texts)
        {
            Assert.False(string.IsNullOrWhiteSpace(text), name);
            Assert.Equal(Placeholders(english[name]), Placeholders(text));
        }
    }

    [Fact]
    public void The_language_can_be_changed()
    {
        try
        {
            Strings.Use("vi");
            Assert.Equal("Lưu", Strings.Settings_Save);
            Strings.Use("en");
            Assert.Equal("Save", Strings.Settings_Save);
        }
        finally
        {
            Strings.Use(Strings.Automatic);
        }
    }

    [Fact]
    public void An_unknown_language_follows_windows()
    {
        Assert.Equal("vi", Settings.Parse("""{ "language": "vi" }""").Language);
        Assert.Equal(Strings.Automatic, Settings.Parse("""{ "language": "xx" }""").Language);
        Assert.Equal(Strings.Automatic, Settings.Parse("""{ "language": null }""").Language);
        Assert.Equal(Strings.Automatic, Settings.Parse("{}").Language);
    }

    private static Dictionary<string, string> Read(CultureInfo culture) =>
        Strings.Resources.GetResourceSet(culture, createIfNotExists: true, tryParents: false)!
            .Cast<DictionaryEntry>().ToDictionary(e => (string)e.Key, e => (string)e.Value!);

    private static string[] Placeholders(string text) =>
        [.. Regex.Matches(text, @"\{\d+\}").Select(m => m.Value).Order()];
}
