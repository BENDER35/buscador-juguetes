# Beginner's guide (English)

Learn how to use, understand and extend the toy search tool step by step.

## 1. The idea

When you search for "toys" in an online shop, the browser downloads an HTML page. That page usually contains product data in a **semantic** form:

- **JSON-LD**: a `<script type="application/ld+json">` block with `Product` objects from [schema.org](https://schema.org/Product).
- **Microdata**: HTML elements with `itemtype=".../Product"` and `itemprop="name"`, `itemprop="price"`, etc.
- **CSS selectors**: as a fallback, product cards are matched by classes (`div.product`, `h3`, `span.price`).

The tool tries all three strategies, merges the results and removes duplicates. That is why it works on many shops without shop-specific code.

## 2. Set up Python

1. Install Python 3.10 or newer.
2. Open a terminal in the project folder.
3. Create a virtual environment:

   ```bash
   python3 -m venv .venv
   source .venv/bin/activate        # PowerShell: .venv\Scripts\Activate.ps1
   pip install -r requirements.txt
   ```

4. Check the installation:

   ```bash
   python3 toy_search.py --list-stores
   ```

## 3. Your first search

```bash
python3 toy_search.py "wooden toys"
```

You will see notices such as `→ Amazon.es (amazon_es)` and a table with store, product, price and link.

If a store reports `0 products`, its HTML does not expose readable data or the request was blocked. Try another store with `--stores`.

### Save the results

```bash
python3 toy_search.py "soft toys" --format csv -o toys.csv
python3 toy_search.py "soft toys" --format json -o toys.json
python3 toy_search.py "soft toys" --format md -o toys.md
```

The Python CSV includes a UTF-8 BOM so Excel shows accented characters correctly.

## 4. Most useful options

| Goal | Option |
| --- | --- |
| Search only two stores | `--stores amazon_es,carrefour_es` |
| Skip a store | `--exclude-stores walmart_us` |
| More results per store | `--max-pages 3` |
| Only items under 20 | `--max-price 20` |
| Sort by price | `--sort price` |
| Be gentle with a site | `--delay 2` (default: 1 second) |

Full example:

```bash
python3 toy_search.py "lego duplo" --stores amazon_es,fnac_es --max-pages 2 --max-price 50 --sort price --format csv -o duplo.csv
```

## 5. How prices are parsed

| Text on the page | Value | Currency |
| --- | --- | --- |
| `1.299,00 €` | 1299.00 | EUR |
| `19,99 EUR` | 19.99 | EUR |
| `$12.50` | 12.50 | USD |
| `1 200,50 €` | 1200.50 | EUR |

Rule of thumb: when both `,` and `.` appear, the last one is the decimal separator; with only one separator, the number of trailing digits decides.

## 6. Add a store

1. Open `stores.json` and copy an existing store block.
2. Change `id`, `name`, `country` and `search_url`.
3. Find the query parameter: search on the site and look at the URL. `?q=toy` means `"query_param": "q"`.
4. Test with `python3 toy_search.py "toy" --stores YOUR_ID --format md`.
5. If nothing is extracted, open the site, press **F12**, go to **Elements**, inspect one product card and fill in `selectors` (`card`, `title`, `price`, `link`, `image`).

```json
"selectors": {
  "card": "article.product",
  "title": "h2",
  "price": "span.price",
  "link": "a[href]",
  "image": "img[src]"
}
```

## 7. Test offline

```bash
python3 -m http.server 8765 --bind 127.0.0.1   # terminal 1, project root
python3 toy_search.py toys --config tests/stores.local.json --delay 0
```

The fake `demo_local` store returns four sample products.

## 8. Windows (.NET) version

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download), then from **Command Prompt** or **PowerShell**:

```bat
dotnet build ToySearch.Net\ToySearch.Net.csproj
dotnet run --project ToySearch.Net\ToySearch.Net.csproj -- "wooden toys" --format csv -o results.csv
```

Options and formats match the Python version. To build a self-contained executable:

```bat
dotnet publish ToySearch.Net\ToySearch.Net.csproj -c Release -r win-x64 --self-contained true -o publish
publish\buscar-juguetes.exe "soft toys" --sort price
```

`buscar-juguetes.bat` is a shortcut that runs `dotnet run` for you.

## 9. Be respectful

By default the tool reads `/robots.txt` for every domain and skips disallowed paths. A `403` or `429` response means the shop blocked the request; the tool moves on to the next store.

`--no-robots` exists only for controlled environments or your own pages. Use it **only** with the owner's permission.

## 10. Exercises

1. Search "kids bikes" and save the result as Markdown.
2. Add a shop from your country to `stores.json` and count the extracted products.
3. Compare prices for the same toy in three stores using `--sort price`.
4. Write a script that reads the CSV and computes the average price per store.
5. Run the .NET version with `--delay 2` and compare it with Python.

## 11. Troubleshooting

| Symptom | Likely cause | Fix |
| --- | --- | --- |
| `No products extracted` | JavaScript-rendered page | Try another store or edit `selectors`. |
| `403` / `429` | Temporary block or too many requests | Increase `--delay` and wait a few minutes. |
| Garbled accents in the console | Console encoding | Use `-o results.csv` and open it in Excel. |
| `stores.json not found` | Wrong working directory | Pass `--config path/to/stores.json`. |
| `requests` missing | Virtual environment not active | Activate `.venv` and install `requirements.txt`. |
