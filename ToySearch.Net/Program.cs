using System.Text;
using ToySearchNet.Models;
using ToySearchNet.Services;

Console.OutputEncoding = Encoding.UTF8;

var options = ParseArgs(args);
if (options.ShowHelp)
{
    PrintHelp();
    return 0;
}

var configPath = options.Config ?? FindCatalog();
if (!File.Exists(configPath))
{
    Console.Error.WriteLine($"No encuentro stores.json en {configPath}. Usa --config.");
    return 2;
}
var catalog = StoreCatalog.Load(configPath);

if (options.ListStores)
{
    Console.WriteLine($"{"ID".PadRight(22)} {"PAÍS".PadRight(5)} TIENDA");
    foreach (var store in catalog.Stores)
    {
        Console.WriteLine($"{store.Id.PadRight(22)} {store.Country.PadRight(5)} {store.Name}");
    }
    return 0;
}

if (string.IsNullOrWhiteSpace(options.Query))
{
    Console.Error.WriteLine("Error: indica un texto de búsqueda. Ejemplo: buscar-juguetes \"peluches\"");
    return 2;
}

var stores = catalog.Selected(options.Include, options.Exclude);
if (stores.Count == 0)
{
    Console.Error.WriteLine("Error: no hay tiendas seleccionadas. Revisa --stores / --exclude-stores.");
    return 2;
}

var results = new List<Product>();
using (var client = new PoliteHttpClient(options.Delay, options.Timeout, options.Retries,
    options.UserAgent, !options.NoRobots, options.Quiet))
{
    foreach (var store in stores)
    {
        Log($"→ {store.Name} ({store.Id})", options.Quiet);
        var found = new List<Product>();
        for (var page = 1; page <= Math.Max(1, options.MaxPages); page++)
        {
            var url = store.SearchUrlFor(options.Query, page);
            var html = await client.GetAsync(url, store.Headers);
            if (html == null) break;
            var pageProducts = HtmlExtractor.Extract(html, url, store.Name, store.CurrencyHint, store.Selectors);
            if (pageProducts.Count == 0)
            {
                Log($"  Sin productos extraíbles en {url}", options.Quiet);
                break;
            }
            found.AddRange(pageProducts);
            if (options.Limit > 0 && found.Count >= options.Limit)
            {
                found = found.Take(options.Limit).ToList();
                break;
            }
        }
        Log($"  {found.Count} productos", options.Quiet);
        results.AddRange(found);
    }
}

if (options.MinPrice.HasValue) results = results.Where(p => p.Price >= options.MinPrice).ToList();
if (options.MaxPrice.HasValue) results = results.Where(p => p.Price <= options.MaxPrice).ToList();

results = options.Sort switch
{
    "price" => results.OrderBy(p => p.Price ?? decimal.MaxValue).ToList(),
    "title" => results.OrderBy(p => p.Title, StringComparer.OrdinalIgnoreCase).ToList(),
    "rating" => results.OrderByDescending(p => p.Rating ?? 0).ToList(),
    _ => results.OrderBy(p => p.Store, StringComparer.OrdinalIgnoreCase)
        .ThenBy(p => p.Title, StringComparer.OrdinalIgnoreCase).ToList()
};

var output = Exporters.Export(results, options.Query, options.Format);
if (!string.IsNullOrEmpty(options.Output))
{
    await File.WriteAllTextAsync(options.Output, output, Encoding.UTF8);
    Log($"Guardado en {options.Output} ({results.Count} resultados)", options.Quiet);
}
else
{
    Console.WriteLine(output);
}
return 0;

static void Log(string message, bool quiet)
{
    if (!quiet) Console.Error.WriteLine(message);
}

static string FindCatalog()
{
    var besideExe = Path.Combine(AppContext.BaseDirectory, "stores.json");
    if (File.Exists(besideExe)) return besideExe;
    return Path.Combine(Directory.GetCurrentDirectory(), "stores.json");
}

static void PrintHelp()
{
    Console.WriteLine("""
        Buscador de juguetes infantiles multi-tienda (.NET)

        Uso:
          buscar-juguetes <búsqueda> [opciones]

        Opciones:
          --stores id,id            IDs de tiendas (por defecto todas)
          --exclude-stores id,id    IDs a excluir
          --list-stores             Lista el catálogo y sale
          --config ruta             Ruta a stores.json
          --max-pages N             Páginas por tienda (por defecto 1)
          --limit N                 Máximo por tienda (0 = sin límite)
          --min-price / --max-price Filtros de precio
          --sort store|price|title|rating
          --format table|json|csv|md
          -o, --output archivo      Guarda la salida
          --delay segundos          Retraso entre peticiones al mismo dominio
          --timeout segundos        Timeout HTTP
          --retries N               Reintentos
          --no-robots               No consultar robots.txt
          --quiet                   Silencia avisos
          -h, --help                Esta ayuda

        Ejemplo:
          buscar-juguetes "juguetes de madera" --max-pages 2 --format csv -o resultados.csv
        """);
}

static Options ParseArgs(string[] args)
{
    var options = new Options();
    var query = new List<string>();
    for (var i = 0; i < args.Length; i++)
    {
        var arg = args[i];
        switch (arg)
        {
            case "-h" or "--help": options.ShowHelp = true; break;
            case "--list-stores": options.ListStores = true; break;
            case "--no-robots": options.NoRobots = true; break;
            case "--quiet": options.Quiet = true; break;
            case "-o" or "--output": options.Output = Next(args, ref i); break;
            case "--stores": options.Include = Split(Next(args, ref i)); break;
            case "--exclude-stores": options.Exclude = Split(Next(args, ref i)); break;
            case "--config": options.Config = Next(args, ref i); break;
            case "--max-pages": options.MaxPages = int.TryParse(Next(args, ref i), out var p) ? p : 1; break;
            case "--limit": options.Limit = int.TryParse(Next(args, ref i), out var l) ? l : 0; break;
            case "--min-price": options.MinPrice = decimal.TryParse(Next(args, ref i), out var min) ? min : null; break;
            case "--max-price": options.MaxPrice = decimal.TryParse(Next(args, ref i), out var max) ? max : null; break;
            case "--sort": options.Sort = Next(args, ref i); break;
            case "--format": options.Format = Next(args, ref i).ToLowerInvariant(); break;
            case "--delay": options.Delay = double.TryParse(Next(args, ref i), out var d) ? d : 1; break;
            case "--timeout": options.Timeout = double.TryParse(Next(args, ref i), out var t) ? t : 15; break;
            case "--retries": options.Retries = int.TryParse(Next(args, ref i), out var r) ? r : 2; break;
            case "--user-agent": options.UserAgent = Next(args, ref i); break;
            default:
                if (arg.StartsWith('-'))
                {
                    Console.Error.WriteLine($"Opción desconocida: {arg}");
                    options.ShowHelp = true;
                }
                else
                {
                    query.Add(arg);
                }
                break;
        }
    }
    options.Query = string.Join(" ", query);
    return options;
}

static string Next(string[] args, ref int i)
{
    i++;
    return i < args.Length ? args[i] : "";
}

static List<string> Split(string value) => value.Split(',', StringSplitOptions.RemoveEmptyEntries)
    .Select(x => x.Trim()).Where(x => x.Length > 0).ToList();

internal sealed class Options
{
    public bool ShowHelp { get; set; }
    public bool ListStores { get; set; }
    public bool NoRobots { get; set; }
    public bool Quiet { get; set; }
    public string Query { get; set; } = "";
    public string? Config { get; set; }
    public string? Output { get; set; }
    public List<string>? Include { get; set; }
    public List<string>? Exclude { get; set; }
    public int MaxPages { get; set; } = 1;
    public int Limit { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public string Sort { get; set; } = "store";
    public string Format { get; set; } = "table";
    public double Delay { get; set; } = 1;
    public double Timeout { get; set; } = 15;
    public int Retries { get; set; } = 2;
    public string UserAgent { get; set; } =
        "BuscadorJuguetes/1.0 (+https://github.com/BENDER35/buscador-juguetes)";
}
