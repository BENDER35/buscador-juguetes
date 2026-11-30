namespace ToySearchNet.Models;

/// <summary>Resultado normalizado, equivalente a Product del buscador Python.</summary>
public sealed class Product
{
    public string Store { get; set; } = "";
    public string Title { get; set; } = "";
    public string Url { get; set; } = "";
    public decimal? Price { get; set; }
    public string Currency { get; set; } = "";
    public string Image { get; set; } = "";
    public double? Rating { get; set; }
    public string Description { get; set; } = "";
    public string ScrapedAt { get; set; } = DateTimeOffset.UtcNow.ToString("o");
}
