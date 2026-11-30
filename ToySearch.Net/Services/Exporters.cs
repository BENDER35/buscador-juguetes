using System.Globalization;
using System.Text;
using System.Text.Json;
using ToySearchNet.Models;

namespace ToySearchNet.Services;

public static class Exporters
{
    public static string Export(List<Product> products, string query, string format)
    {
        return format switch
        {
            "json" => JsonSerializer.Serialize(
                new { query, count = products.Count, products },
                new JsonSerializerOptions { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
            "csv" => Csv(products),
            "md" => Markdown(products, query),
            _ => Table(products)
        };
    }

    private static string Csv(List<Product> products)
    {
        var sb = new StringBuilder();
        sb.AppendLine("store,title,price,currency,url,rating,image,description,scraped_at");
        foreach (var p in products)
        {
            sb.AppendLine(string.Join(",", new[]
            {
                Cell(p.Store), Cell(p.Title), p.Price?.ToString("0.00", CultureInfo.InvariantCulture) ?? "",
                Cell(p.Currency), Cell(p.Url), p.Rating?.ToString("0.0", CultureInfo.InvariantCulture) ?? "",
                Cell(p.Image), Cell(p.Description), Cell(p.ScrapedAt)
            }));
        }
        return sb.ToString();
    }

    private static string Cell(string? value)
    {
        var text = value ?? "";
        return text.Contains(',') || text.Contains('"') || text.Contains('\n')
            ? $"\"{text.Replace("\"", "\"\"")}\""
            : text;
    }

    private static string Markdown(List<Product> products, string query)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"# Resultados para \"{query}\"");
        sb.AppendLine();
        sb.AppendLine($"**{products.Count} productos**");
        sb.AppendLine();
        sb.AppendLine("| Tienda | Producto | Precio | Enlace |");
        sb.AppendLine("| --- | --- | ---: | --- |");
        foreach (var p in products)
        {
            var price = p.Price == null ? "—" : $"{p.Price?.ToString("0.00", CultureInfo.InvariantCulture)} {p.Currency}".Trim();
            var title = p.Title.Replace("|", "\\|");
            if (title.Length > 90) title = title[..90];
            sb.AppendLine($"| {p.Store} | {title} | {price} | [ver]({p.Url}) |");
        }
        return sb.ToString();
    }

    private static string Table(List<Product> products, int limit = 40)
    {
        if (products.Count == 0)
        {
            return "Sin resultados. Prueba otra búsqueda o revisa los avisos anteriores.";
        }
        var rows = products.Take(limit).ToList();
        var storeW = Math.Max(6, rows.Max(p => p.Store.Length));
        var titleW = Math.Min(70, Math.Max(8, rows.Max(p => p.Title.Length)));
        var header = $"{"TIENDA".PadRight(storeW)}  {"PRODUCTO".PadRight(titleW)}  {"PRECIO".PadRight(16)}  ENLACE";
        var sb = new StringBuilder();
        sb.AppendLine(header);
        sb.AppendLine(new string('-', header.Length));
        foreach (var p in rows)
        {
            var price = p.Price == null ? "—" : $"{p.Price?.ToString("0.00", CultureInfo.InvariantCulture)} {p.Currency}".Trim();
            var title = p.Title.Length > titleW ? p.Title[..titleW] : p.Title;
            var url = p.Url.Length > 70 ? p.Url[..70] : p.Url;
            sb.AppendLine($"{p.Store.PadRight(storeW)}  {title.PadRight(titleW)}  {price.PadRight(16)}  {url}");
        }
        if (products.Count > limit)
        {
            sb.AppendLine($"... y {products.Count - limit} resultados más (usa --output para ver todos).");
        }
        return sb.ToString();
    }
}
