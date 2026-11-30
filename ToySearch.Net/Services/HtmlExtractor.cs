using System.Globalization;
using System.Text.RegularExpressions;
using System.Text.Json;
using HtmlAgilityPack;
using ToySearchNet.Models;

namespace ToySearchNet.Services;

/// <summary>Extracción con JSON-LD, microdatos y selectores configurables.</summary>
public static class HtmlExtractor
{
    private static readonly Regex NumberRegex = new(@"\d[\d.,\s\u00A0]*", RegexOptions.Compiled);

    public static List<Product> Extract(string html, string baseUrl, string store,
        string currencyHint, Dictionary<string, string> selectors)
    {
        var doc = new HtmlDocument();
        doc.LoadHtml(html);
        var products = new List<Product>();
        products.AddRange(FromJsonLd(doc, baseUrl, store, currencyHint));
        products.AddRange(FromMicrodata(doc, baseUrl, store, currencyHint));
        if (selectors.TryGetValue("card", out var cardCss) && !string.IsNullOrEmpty(cardCss))
        {
            products.AddRange(FromSelectors(doc, selectors, baseUrl, store, currencyHint, cardCss));
        }
        return products.GroupBy(p => string.IsNullOrEmpty(p.Url) ? p.Title : p.Url.Split('?')[0].TrimEnd('/'))
            .Select(g => g.First()).ToList();
    }

    private static List<Product> FromJsonLd(HtmlDocument doc, string baseUrl, string store, string hint)
    {
        var results = new List<Product>();
        var scripts = doc.DocumentNode.SelectNodes("//script[contains(@type,'ld+json')]");
        if (scripts == null) return results;
        foreach (var script in scripts)
        {
            try
            {
                using var json = JsonDocument.Parse(script.InnerHtml);
                Walk(json.RootElement, baseUrl, store, hint, results);
            }
            catch (JsonException) { }
        }
        return results;
    }

    private static void Walk(JsonElement node, string baseUrl, string store, string hint, List<Product> results)
    {
        if (node.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in node.EnumerateArray()) Walk(item, baseUrl, store, hint, results);
            return;
        }
        if (node.ValueKind != JsonValueKind.Object) return;

        var types = new List<string>();
        if (node.TryGetProperty("@type", out var t))
        {
            if (t.ValueKind == JsonValueKind.String) types.Add((t.GetString() ?? "").ToLowerInvariant());
            if (t.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in t.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String) types.Add((item.GetString() ?? "").ToLowerInvariant());
                }
            }
        }
        var isProduct = types.Contains("product") || types.Contains("productgroup");
        var isNamedOffer = types.Contains("offer") && !string.IsNullOrEmpty(Str(node, "name"));
        if (isProduct || isNamedOffer)
        {
            var product = BuildProduct(
                Str(node, "name", "title"), Str(node, "url", "@id"),
                OfferPrice(node, out var currency), currency,
                ImageOf(node), RatingOf(node), Str(node, "description"),
                baseUrl, store, hint);
            if (product != null) results.Add(product);
        }
        foreach (var property in node.EnumerateObject())
        {
            if (property.Value.ValueKind is JsonValueKind.Object or JsonValueKind.Array)
            {
                Walk(property.Value, baseUrl, store, hint, results);
            }
        }
    }

    private static Product? BuildProduct(string title, string url, decimal? price, string currency,
        string image, double? rating, string description, string baseUrl, string store, string hint)
    {
        if (string.IsNullOrWhiteSpace(title)) return null;
        return new Product
        {
            Store = store,
            Title = title.Length > 300 ? title[..300] : title,
            Url = Absolute(baseUrl, url),
            Price = price,
            Currency = string.IsNullOrEmpty(currency) ? hint : currency,
            Image = Absolute(baseUrl, image),
            Rating = rating,
            Description = description.Length > 500 ? description[..500] : description
        };
    }

    private static string Str(JsonElement node, params string[] names)
    {
        foreach (var name in names)
        {
            if (node.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
            {
                return value.GetString()?.Trim() ?? "";
            }
        }
        return "";
    }

    private static decimal? OfferPrice(JsonElement node, out string currency)
    {
        currency = "";
        if (!node.TryGetProperty("offers", out var offers)) return null;
        if (offers.ValueKind == JsonValueKind.Array && offers.GetArrayLength() > 0) offers = offers[0];
        if (offers.ValueKind != JsonValueKind.Object) return null;
        currency = Str(offers, "priceCurrency").ToUpperInvariant();
        var raw = Str(offers, "price");
        if (string.IsNullOrEmpty(raw) && offers.TryGetProperty("lowPrice", out var low))
        {
            raw = low.ValueKind == JsonValueKind.String ? low.GetString() ?? "" : low.ToString();
        }
        return ParsePrice(raw, out _);
    }

    private static string ImageOf(JsonElement node)
    {
        if (!node.TryGetProperty("image", out var image)) return "";
        if (image.ValueKind == JsonValueKind.String) return image.GetString() ?? "";
        if (image.ValueKind == JsonValueKind.Array && image.GetArrayLength() > 0) return ImageOf(image[0]);
        if (image.ValueKind == JsonValueKind.Object) return Str(image, "url", "@id");
        return "";
    }

    private static double? RatingOf(JsonElement node)
    {
        if (!node.TryGetProperty("aggregateRating", out var rating) || rating.ValueKind != JsonValueKind.Object) return null;
        var raw = Str(rating, "ratingValue");
        return double.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var value) ? value : null;
    }

    private static List<Product> FromMicrodata(HtmlDocument doc, string baseUrl, string store, string hint)
    {
        var results = new List<Product>();
        var nodes = doc.DocumentNode.SelectNodes("//*[@itemtype and (contains(@itemtype,'Product') or contains(@itemtype,'ProductGroup'))]");
        if (nodes == null) return results;
        foreach (var node in nodes)
        {
            var nameNode = node.SelectSingleNode(".//*[@itemprop='name']");
            var title = nameNode?.GetAttributeValue("content", "")?.Trim() ?? "";
            if (string.IsNullOrEmpty(title)) title = nameNode?.InnerText.Trim() ?? "";
            if (string.IsNullOrEmpty(title)) continue;

            var link = node.SelectSingleNode(".//a[@href]");
            var priceNode = node.SelectSingleNode(".//*[@itemprop='price' or @itemprop='lowPrice']");
            var rawPrice = priceNode?.GetAttributeValue("content", "") ?? "";
            if (string.IsNullOrEmpty(rawPrice)) rawPrice = priceNode?.InnerText.Trim() ?? "";
            var currencyNode = node.SelectSingleNode(".//*[@itemprop='priceCurrency']");
            var currency = currencyNode?.GetAttributeValue("content", "")?.Trim().ToUpperInvariant() ?? "";
            if (string.IsNullOrEmpty(currency)) currency = currencyNode?.InnerText.Trim().ToUpperInvariant() ?? "";
            var imageNode = node.SelectSingleNode(".//*[@itemprop='image']");
            var image = imageNode?.GetAttributeValue("content", "") ?? "";
            if (string.IsNullOrEmpty(image)) image = imageNode?.GetAttributeValue("src", "") ?? "";

            var product = BuildProduct(title, link?.GetAttributeValue("href", "") ?? "",
                ParsePrice(rawPrice, out _), currency, image, null, node.InnerText.Trim(), baseUrl, store, hint);
            if (product != null) results.Add(product);
        }
        return results;
    }

    private static List<Product> FromSelectors(HtmlDocument doc, Dictionary<string, string> selectors,
        string baseUrl, string store, string hint, string cardCss)
    {
        var results = new List<Product>();
        var cards = doc.DocumentNode.SelectNodes(CssToXPath.Convert(cardCss));
        if (cards == null) return results;
        foreach (var card in cards)
        {
            var title = NodeText(card, selectors, "title");
            if (string.IsNullOrEmpty(title)) continue;
            var rawPrice = NodeText(card, selectors, "price");
            var price = ParsePrice(rawPrice, out var currency);
            var link = NodeAttr(card, selectors, "link", "href");
            var image = NodeAttr(card, selectors, "image", "src");
            if (string.IsNullOrEmpty(image)) image = NodeAttr(card, selectors, "image", "data-src");
            var product = BuildProduct(title, link, price, currency, image, null, "",
                baseUrl, store, hint);
            if (product != null) results.Add(product);
        }
        return results;
    }

    private static string NodeText(HtmlNode card, Dictionary<string, string> selectors, string key)
    {
        if (!selectors.TryGetValue(key, out var css) || string.IsNullOrEmpty(css)) return "";
        var node = card.SelectSingleNode(CssToXPath.Convert(css));
        return node?.InnerText.Trim() ?? "";
    }

    private static string NodeAttr(HtmlNode card, Dictionary<string, string> selectors, string key, string attr)
    {
        if (!selectors.TryGetValue(key, out var css) || string.IsNullOrEmpty(css)) return "";
        var node = card.SelectSingleNode(CssToXPath.Convert(css));
        return node?.GetAttributeValue(attr, "") ?? "";
    }

    private static string Absolute(string baseUrl, string url)
    {
        if (string.IsNullOrEmpty(url)) return "";
        return Uri.TryCreate(new Uri(baseUrl), url, out var absolute) ? absolute.ToString() : url;
    }

    /// <summary>Interpreta formatos europeos y anglosajones de precio.</summary>
    public static decimal? ParsePrice(string? raw, out string currency)
    {
        currency = "";
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var text = raw.Trim();
        var symbols = new Dictionary<string, string> { ["€"] = "EUR", ["$"] = "USD", ["£"] = "GBP", ["¥"] = "JPY" };
        foreach (var pair in symbols)
        {
            if (text.Contains(pair.Key)) { currency = pair.Value; break; }
        }
        if (string.IsNullOrEmpty(currency))
        {
            var code = Regex.Match(text, @"\b(EUR|USD|GBP|MXN|COP|ARS|CLP)\b", RegexOptions.IgnoreCase);
            if (code.Success) currency = code.Value.ToUpperInvariant();
        }
        var match = NumberRegex.Match(text);
        if (!match.Success) return null;
        var number = match.Value.Replace("\u00A0", "").Replace(" ", "");
        if (number.Contains(',') && number.Contains('.'))
        {
            var decimalSep = number.LastIndexOf(',') > number.LastIndexOf('.') ? ',' : '.';
            var thousandsSep = decimalSep == ',' ? '.' : ',';
            number = number.Replace(thousandsSep.ToString(), "").Replace(decimalSep.ToString(), ".");
        }
        else if (number.Contains(','))
        {
            number = number.Replace(".", "");
            number = number.Length - number.LastIndexOf(',') - 1 == 2
                ? number.Replace(',', '.')
                : number.Replace(",", "");
        }
        else if (number.Contains('.') && (number.Split('.').Length > 2 || number.Split('.')[^1].Length == 3))
        {
            number = number.Replace(".", "");
        }
        return decimal.TryParse(number, NumberStyles.Any, CultureInfo.InvariantCulture, out var value) ? value : null;
    }
}
