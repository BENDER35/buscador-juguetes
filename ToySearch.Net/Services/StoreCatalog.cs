using System.Text.Json;

namespace ToySearchNet.Services;

public sealed record Store(
    string Id,
    string Name,
    string Country,
    string SearchUrl,
    string QueryParam,
    string PageParam,
    int PageStart,
    bool Enabled,
    string CurrencyHint,
    Dictionary<string, string> Selectors,
    Dictionary<string, string> Headers)
{
    public string SearchUrlFor(string query, int page)
    {
        var uri = new Uri(SearchUrl);
        var pairs = new List<string>();
        var existing = uri.Query.TrimStart('?');
        if (!string.IsNullOrEmpty(existing))
        {
            pairs.AddRange(existing.Split('&', StringSplitOptions.RemoveEmptyEntries));
        }
        pairs.Add($"{Uri.EscapeDataString(QueryParam)}={Uri.EscapeDataString(query)}");
        if (page > PageStart)
        {
            pairs.Add($"{Uri.EscapeDataString(PageParam)}={page}");
        }
        var basePath = uri.GetLeftPart(UriPartial.Path);
        return $"{basePath}?{string.Join("&", pairs)}";
    }
}

public sealed class StoreCatalog
{
    public List<Store> Stores { get; } = new();

    public static StoreCatalog Load(string path)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var root = doc.RootElement;
        var defaults = root.TryGetProperty("defaults", out var d) ? d : default;
        var defaultHeaders = new Dictionary<string, string>();
        if (defaults.ValueKind == JsonValueKind.Object &&
            defaults.TryGetProperty("headers", out var hs) && hs.ValueKind == JsonValueKind.Object)
        {
            foreach (var h in hs.EnumerateObject())
            {
                defaultHeaders[h.Name] = h.Value.GetString() ?? "";
            }
        }

        var catalog = new StoreCatalog();
        if (!root.TryGetProperty("stores", out var stores))
        {
            return catalog;
        }
        foreach (var item in stores.EnumerateArray())
        {
            var headers = new Dictionary<string, string>(defaultHeaders);
            if (item.TryGetProperty("headers", out var ih) && ih.ValueKind == JsonValueKind.Object)
            {
                foreach (var h in ih.EnumerateObject())
                {
                    headers[h.Name] = h.Value.GetString() ?? "";
                }
            }
            var selectors = new Dictionary<string, string>();
            if (item.TryGetProperty("selectors", out var sels) && sels.ValueKind == JsonValueKind.Object)
            {
                foreach (var s in sels.EnumerateObject())
                {
                    selectors[s.Name] = s.Value.GetString() ?? "";
                }
            }

            catalog.Stores.Add(new Store(
                Id: GetString(item, "id"),
                Name: GetString(item, "name", "id"),
                Country: GetString(item, "country"),
                SearchUrl: GetString(item, "search_url"),
                QueryParam: GetString(item, "query_param",
                    defaults.ValueKind == JsonValueKind.Object ? GetString(defaults, "query_param", "q") : "q"),
                PageParam: GetString(item, "page_param",
                    defaults.ValueKind == JsonValueKind.Object ? GetString(defaults, "page_param", "page") : "page"),
                PageStart: GetInt(item, "page_start", 1),
                Enabled: !item.TryGetProperty("enabled", out var en) || en.ValueKind != JsonValueKind.False,
                CurrencyHint: GetString(item, "currency_hint"),
                Selectors: selectors,
                Headers: headers));
        }
        return catalog;
    }

    public List<Store> Selected(List<string>? include, List<string>? exclude)
    {
        var result = Stores.Where(s => s.Enabled).ToList();
        if (include is { Count: > 0 })
        {
            var wanted = include.Select(x => x.Trim().ToLowerInvariant()).ToHashSet();
            result = result.Where(s => wanted.Contains(s.Id.ToLowerInvariant())).ToList();
        }
        if (exclude is { Count: > 0 })
        {
            var unwanted = exclude.Select(x => x.Trim().ToLowerInvariant()).ToHashSet();
            result = result.Where(s => !unwanted.Contains(s.Id.ToLowerInvariant())).ToList();
        }
        return result;
    }

    private static string GetString(JsonElement el, string name, string fallback = "")
    {
        if (el.ValueKind == JsonValueKind.Object && el.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
        {
            return value.GetString() ?? fallback;
        }
        return fallback;
    }

    private static int GetInt(JsonElement el, string name, int fallback)
    {
        return el.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var n)
            ? n
            : fallback;
    }
}
