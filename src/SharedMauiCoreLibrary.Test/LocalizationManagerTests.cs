using AndreasReitberger.Shared.Core.Localization;

namespace SharedMauiCoreLibrary.Test;

public class LocalizationManagerTests
{
    static LocalizationManager CreateManager(params string[] codes)
        => new() { Languages = [.. codes.Select(code => new LocalizationInfo(code))] };

    [TestCase("de-DE", "de-DE")]
    [TestCase("de-AT", "de-DE")]
    [TestCase("de", "de-DE")]
    [TestCase("zh-HK", "zh-TW")]
    [TestCase("fr-FR", "en-US")]
    [TestCase("not a culture!", "en-US")]
    public void InitialLanguage_UsesTheBestMatch(string code, string expected)
    {
        LocalizationManager manager = CreateManager("en-US", "de-DE", "zh-CN", "zh-TW");
        manager.InitialLanguage(code);
        Assert.That(manager.CurrentLanguage?.Code, Is.EqualTo(expected));
        Assert.That(manager.CurrentCulture?.Name, Is.EqualTo(expected));
    }

    [Test]
    public void InitialLanguage_WorksWithoutLanguages()
    {
        LocalizationManager manager = CreateManager();
        manager.InitialLanguage("de-DE");
        Assert.That(manager.CurrentCulture?.Name, Is.EqualTo("en-US"));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Change_RaisesTheEventAfterASuccessfulFunction(bool succeeded)
    {
        LocalizationManager manager = CreateManager("en-US", "de-DE");
        List<string> calls = [];
        manager.LanguageChanged += (_, _) => calls.Add("event");

        bool result = manager.Change(manager.Languages[1], _ => { calls.Add("function"); return succeeded; });

        Assert.That(result, Is.EqualTo(succeeded));
        Assert.That(calls, Is.EqualTo(succeeded ? new[] { "function", "event" } : ["function"]));
    }
}
