using System.Text;
using System.Text.RegularExpressions;

namespace ToySearchNet.Services;

/// <summary>Convierte un subconjunto de selectores CSS a XPath para HtmlAgilityPack.</summary>
public static class CssToXPath
{
    private static readonly Regex Compound = new(
        @"^(?<tag>[a-zA-Z][\w-]*)?(?<classes>(?:[.#][\w-]+)*)(?<attrs>(?:\[[^\]]+\])*)$",
        RegexOptions.Compiled);

    public static string Convert(string css)
    {
        if (string.IsNullOrWhiteSpace(css)) return ".//*";
        var tokens = Split(css.Trim());
        var sb = new StringBuilder();
        for (var i = 0; i < tokens.Count; i++)
        {
            var token = tokens[i];
            if (token == ">")
            {
                sb.Append('/');
                continue;
            }
            if (token == " ")
            {
                sb.Append("//");
                continue;
            }
            var match = Compound.Match(token.Trim());
            if (!match.Success)
            {
                sb.Append(i == 0 ? ".//*" : "/*");
                continue;
            }
            var step = match.Groups["tag"].Success ? match.Groups["tag"].Value : "*";
            foreach (Match cls in Regex.Matches(match.Groups["classes"].Value, @"([.#])([\w-]+)"))
            {
                var name = cls.Groups[2].Value;
                if (cls.Groups[1].Value == ".")
                {
                    step += $"[contains(concat(' ', normalize-space(@class), ' '), ' {name} ')]";
                }
                else
                {
                    step += $"[@id='{name}']";
                }
            }
            foreach (Match attr in Regex.Matches(match.Groups["attrs"].Value, @"\[([^\]=]+)(?:=['""]?([^'""\]]*)['""]?)?\]"))
            {
                var name = attr.Groups[1].Value.Trim();
                step += attr.Groups[2].Success
                    ? $"[@{name}='{attr.Groups[2].Value}']"
                    : $"[@{name}]";
            }
            sb.Append(i == 0 ? ".//" : "");
            sb.Append(step);
        }
        var result = sb.ToString();
        return result.StartsWith('/') && !result.StartsWith(".//") ? "." + result : result;
    }

    private static List<string> Split(string css)
    {
        var parts = new List<string>();
        var current = new StringBuilder();
        var depth = 0;
        char quote = '\0';
        foreach (var ch in css)
        {
            if (quote != '\0')
            {
                current.Append(ch);
                if (ch == quote) quote = '\0';
                continue;
            }
            if (ch is '\'' or '"')
            {
                quote = ch;
                current.Append(ch);
                continue;
            }
            if (ch == '[') depth++;
            if (ch == ']') depth--;
            if (depth == 0 && (ch == '>' || char.IsWhiteSpace(ch)))
            {
                if (current.Length > 0) parts.Add(current.ToString().Trim());
                parts.Add(ch == '>' ? ">" : " ");
                current.Clear();
            }
            else
            {
                current.Append(ch);
            }
        }
        if (current.Length > 0) parts.Add(current.ToString().Trim());
        return parts.Where(p => p.Length > 0).ToList();
    }
}
