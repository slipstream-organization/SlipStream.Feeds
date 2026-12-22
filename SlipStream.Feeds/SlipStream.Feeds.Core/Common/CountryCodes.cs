namespace SlipStream.Feeds.Core.Common;
public static class CountryCodes
{
    private static readonly Dictionary<string, string> Codes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Australia"] = "au",
        ["Austria"] = "at",
        ["Azerbaijan"] = "az",
        ["Bahrain"] = "bh",
        ["Belgium"] = "be",
        ["Brazil"] = "br",
        ["Canada"] = "ca",
        ["China"] = "cn",
        ["France"] = "fr",
        ["Germany"] = "de",
        ["Hungary"] = "hu",
        ["Italy"] = "it",
        ["Japan"] = "jp",
        ["Mexico"] = "mx",
        ["Monaco"] = "mc",
        ["Netherlands"] = "nl",
        ["Portugal"] = "pt",
        ["Qatar"] = "qa",
        ["Russia"] = "ru",
        ["Saudi Arabia"] = "sa",
        ["Singapore"] = "sg",
        ["Spain"] = "es",
        ["Turkey"] = "tr",
        ["UAE"] = "ae",
        ["United Arab Emirates"] = "ae",
        ["UK"] = "gb",
        ["United Kingdom"] = "gb",
        ["Great Britain"] = "gb",
        ["USA"] = "us",
        ["United States"] = "us",
    };

    public static string? Get(string? country)
    {
        if (string.IsNullOrWhiteSpace(country))
        {
            return null;
        }

        return Codes.TryGetValue(country.Trim(), out var code) ? code : null;
    }
}
