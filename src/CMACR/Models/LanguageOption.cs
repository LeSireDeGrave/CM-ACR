namespace CMACR.Models;

public sealed record LanguageOption(string Culture, string Code, string NativeName, string Flag, bool Selected)
{
    public string Check => Selected ? "✓" : "";
}
