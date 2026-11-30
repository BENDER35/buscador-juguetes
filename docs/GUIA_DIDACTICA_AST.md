# Guía didáctica n'asturianu (bable)

Aprende a usar, entender y ampliar el buscador de xuguetes pasu a pasu. Nun faen falta conocencies de programación pa los dos primeros apartaos.

## 1. La idea

Cuando busques «xuguetes» nuna tienda en llinia, el navegador baxa una páxina HTML. Esa páxina suel tener los datos de los productos de forma **semántica**, ye dicir, etiquetaos pa que les máquines los entiendan:

- **JSON-LD**: un bloque `<script type="application/ld+json">` con oxetos `Product` de [schema.org](https://schema.org/Product).
- **Microdatos**: etiquetes HTML con atributos `itemtype=".../Product"` ya `itemprop="name"`, `itemprop="price"`, etc.
- **Selectores CSS**: si lo anterior nun esiste, busquen les tarxetes de productu por clases (`div.productu`, `h3`, `span.preciu`).

El buscador prueba les trés víes, xunta los resultaos y quita los duplicaos. Por eso funciona en munches tiendes ensin códigu específico pa ca una.

## 2. Preparar l'entornu (Python)

1. Instala Python 3.10 o superior.
2. Abre una terminal na carpeta del proyeutu.
3. Crea un entornu virtual pa nun mezclar dependencies:

   ```bash
   python3 -m venv .venv
   source .venv/bin/activate        # PowerShell: .venv\Scripts\Activate.ps1
   pip install -r requirements.txt
   ```

4. Comprueba que funciona:

   ```bash
   python3 toy_search.py --list-stores
   ```

## 3. La to primer busca

```bash
python3 toy_search.py "xuguetes de madera"
```

Verás avisos como `→ Amazon.es (amazon_es)` y, al final, una tabla con tienda, productu, preciu ya enllaz.

Si una tienda amuesa `0 productos`, el so HTML nun da datos llibles o bloqueó la petición. Nun ye un error del programa: prueba con `--stores` otra tienda.

### Guardar los resultaos

```bash
python3 toy_search.py "peluches" --format csv -o peluches.csv
python3 toy_search.py "peluches" --format json -o peluches.json
python3 toy_search.py "peluches" --format md -o peluches.md
```

El CSV de Python lleva BOM UTF-8 por que Excel amuese bien los acentos.

## 4. Opciones que más s'usen

| Quieres... | Opción |
| --- | --- |
| Buscar solo en dos tiendes | `--stores amazon_es,carrefour_es` |
| Quitar una tienda | `--exclude-stores walmart_us` |
| Más resultaos por tienda | `--max-pages 3` |
| Ver solo hasta 20 € | `--max-price 20` |
| Ordenar por preciu | `--sort price` |
| Nun saturar una web | `--delay 2` (por defectu, 1 segundu) |

Exemplu completu:

```bash
python3 toy_search.py "lego duplo" --stores amazon_es,fnac_es --max-pages 2 --max-price 50 --sort price --format csv -o duplo.csv
```

## 5. Cómo s'interpreta'l preciu

Los comercios escriben los precios de munches maneres. El normalizador entiende:

| Testu na web | Resultáu | Moneda |
| --- | --- | --- |
| `1.299,00 €` | 1299.00 | EUR |
| `19,99 EUR` | 19.99 | EUR |
| `$12.50` | 12.50 | USD |
| `1 200,50 €` | 1200.50 | EUR |

Regla práutica: si apaecen la coma y el puntu, la postrera ye'l separador decimal; si solo apaez una, decídelo'l númberu de decimales.

## 6. Amestar una tienda nueva

1. Abre `stores.json`.
2. Copia un bloque de tienda y cambia `id`, `name`, `country` ya `search_url`.
3. Averigua'l parámetru de busca: entra na web, busca «peluche» y mira la URL. Si diz `?q=peluche`, usa `"query_param": "q"`.
4. Comprueba con `python3 toy_search.py "peluche" --stores TU_ID --format md`.
5. Si nun salen productos, abre la web, pulsa **F12**, pestaña **Elementos**, mira'l HTML d'una tarxeta y rellena `selectors`: `card`, `title`, `price`, `link` ya `image`.

Exemplu:

```json
"selectors": {
  "card": "article.productu",
  "title": "h2",
  "price": "span.preciu",
  "link": "a[href]",
  "image": "img[src]"
}
```

## 7. Probar ensin internet

```bash
python3 -m http.server 8765 --bind 127.0.0.1   # terminal 1, dende la raíz
python3 toy_search.py xuguetes --config tests/stores.local.json --delay 0
```

La tienda falsa `demo_local` devuelve 4 productos d'exemplu. Sirve pa comprobar que la instalación funciona ensin depender de webs externes.

## 8. Versión pa Windows (.NET)

Necesites el [SDK de .NET 10](https://dotnet.microsoft.com/download). Dende'l **Símbolu del sistema** o **PowerShell**, na carpeta del proyeutu:

```bat
dotnet build ToySearch.Net\ToySearch.Net.csproj
dotnet run --project ToySearch.Net\ToySearch.Net.csproj -- "xuguetes de madera" --format csv -o resultaos.csv
```

Les opciones y formatos son los mesmos que en Python. Pa crear un exe autoconteníu:

```bat
dotnet publish ToySearch.Net\ToySearch.Net.csproj -c Release -r win-x64 --self-contained true -o publish
publish\buscar-juguetes.exe "peluches" --sort price
```

El llanzador `buscar-juguetes.bat` executa `dotnet run` por ti.

## 9. Respetar les normes de ca web

Por defectu lées el `/robots.txt` de ca dominiu y omítense les rutes prohibíes. Si una tienda bloquea l'accesu, el programa amuesa `[http] 403 ...` y sigue coles demás.

La opción `--no-robots` esiste solo n'entornos controlaos o en páxines propies. Úsala **namás** cuando tengas permisu del titular.

## 10. Exercicios propuestos

1. Busca «bicis infantiles» y guarda'l resultáu en Markdown.
2. Amesta una tienda del to país a `stores.json` y cuenta cuántos productos estrái.
3. Compara los precios d'un mesmu xuguete en tres tiendes con `--sort price`.
4. Crea un script que llea'l CSV y calcule la media de preciu por tienda.
5. Executa la versión .NET con `--delay 2` y compara los resultaos con Python.

## 11. Problemes habituales

| Síntoma | Causa probable | Solución |
| --- | --- | --- |
| `Sin productos extraíbles` | La web carga los datos con JavaScript | Prueba otra tienda o edita `selectors`. |
| `403` / `429` | Bloquéu temporal o demasiaes peticiones | Aumenta `--delay` y espera unos minutos. |
| `Muñeca` vese mal na terminal | Codificación de la consola | Usa `-o resultaos.csv` y ábrelo con Excel. |
| `No encuentro stores.json` | Tás n'otra carpeta | Usa `--config ruta/a/stores.json`. |
| Python nun atopa `requests` | Entornu virtual desactiváu | Activa `.venv` ya instala `requirements.txt`. |
