using KLoud.Core.Config;
using KLoud.Core.Localization;

namespace KLoud.Core.Tests;

public class LocalizationTests
{
    [Fact]
    public void Every_key_is_translated_in_both_languages()
    {
        var english = Strings.English.Keys.ToHashSet();
        var italian = Strings.Italian.Keys.ToHashSet();

        Assert.Empty(english.Except(italian));
        Assert.Empty(italian.Except(english));
        Assert.All(Strings.English.Concat(Strings.Italian), kv => Assert.False(string.IsNullOrWhiteSpace(kv.Value), kv.Key));
    }

    [Fact]
    public void Placeholders_match_between_languages()
    {
        foreach (var (key, en) in Strings.English)
        {
            var it = Strings.Italian[key];
            Assert.True(Placeholders(en).SetEquals(Placeholders(it)), key);
        }
    }

    [Fact]
    public void Device_names_fit_the_display()
    {
        foreach (var dict in new[] { Strings.English, Strings.Italian })
        {
            foreach (var (key, value) in dict.Where(kv => kv.Key.StartsWith("Device", StringComparison.Ordinal)))
            {
                Assert.True(value.Length <= 16, key);
                Assert.True(value.All(c => c < 128), key);
            }
        }
    }

    [Fact]
    public void Missing_key_falls_back_to_the_key()
    {
        Assert.Equal("NoSuchKey", Strings.Get(AppLanguage.Italian, "NoSuchKey"));
    }

    [Fact]
    public void English_is_the_default_language()
    {
        Assert.Equal(AppLanguage.English, new AppConfig().Language);
    }

    [Fact]
    public void Language_change_notifies_bindings()
    {
        var loc = Loc.Instance;
        var original = loc.Language;
        var changed = new List<string?>();
        void Handler(object? s, System.ComponentModel.PropertyChangedEventArgs e) => changed.Add(e.PropertyName);
        loc.PropertyChanged += Handler;
        try
        {
            loc.Language = original == AppLanguage.English ? AppLanguage.Italian : AppLanguage.English;
            Assert.Contains("Item[]", changed);
            Assert.Equal(Strings.Get(loc.Language, "Save"), loc["Save"]);
        }
        finally
        {
            loc.PropertyChanged -= Handler;
            loc.Language = original;
        }
    }

    private static HashSet<string> Placeholders(string text) =>
        System.Text.RegularExpressions.Regex.Matches(text, @"\{(\d+)").Select(m => m.Groups[1].Value).ToHashSet();
}
