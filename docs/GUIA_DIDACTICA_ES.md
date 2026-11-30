# Guía didáctica en español

Aprende a usar, entender y ampliar el buscador de juguetes paso a paso. No hacen falta conocimientos de programación para los dos primeros apartados.

## 1. La idea

Cuando buscas «juguetes» en una tienda en línea, el navegador descarga una página HTML. Esa página suele incluir los datos de los productos de forma **semántica**, es decir, etiquetados para que las máquinas los entiendan:

- **JSON-LD**: un bloque `<script type="application/ld+json">` con objetos `Product` de [schema.org](https://schema.org/Product).
- **Microdatos**: elementos HTML con `itemtype=".../Product"` y atributos `itemprop="name"`, `itemprop="price"`, etc.
- **Selectores CSS**: si lo anterior no existe, se buscan las tarjetas de producto por clases (`div.producto`, `h3`, `span.precio`).

El buscador prueba las tres vías, junta los resultados y elimina duplicados. Por eso funciona en muchas tiendas sin código específico para cada una.

## 2. Preparar el entorno (Python)

1. Instala Python 3.10 o superior.
2. Abre una terminal en la carpeta del proyecto.
3. Crea un entorno virtual para no mezclar dependencias:

   ```bash
   python3 -m venv .venv
   source .venv/bin/activate        # PowerShell: .venv\Scripts\Activate.ps1
   pip install -r requirements.txt
   ```

4. Comprueba que funciona:

   ```bash
   python3 toy_search.py --list-stores
   ```

## 3. Tu primera búsqueda

```bash
python3 toy_search.py "juguetes de madera"
```

Verás avisos como `→ Amazon.es (amazon_es)` y, al final, una tabla con tienda, producto, precio y enlace.

Si una tienda muestra `0 productos`, su HTML no expone datos legibles o bloqueó la petición. No es un error del programa: prueba con `--stores` otra tienda.

### Guardar los resultados

```bash
python3 toy_search.py "peluches" --format csv -o peluches.csv
python3 toy_search.py "peluches" --format json -o peluches.json
python3 toy_search.py "peluches" --format md -o peluches.md
```

El CSV de Python incluye BOM UTF-8 para que Excel muestre correctamente los acentos.

## 4. Opciones más útiles

| Quieres... | Opción |
| --- | --- |
| Buscar solo en dos tiendas | `--stores amazon_es,carrefour_es` |
| Quitar una tienda | `--exclude-stores walmart_us` |
| Más resultados por tienda | `--max-pages 3` |
| Ver solo hasta 20 € | `--max-price 20` |
| Ordenar por precio | `--sort price` |
| No saturar una web | `--delay 2` (por defecto, 1 segundo) |

Ejemplo completo:

```bash
python3 toy_search.py "lego duplo" --stores amazon_es,fnac_es --max-pages 2 --max-price 50 --sort price --format csv -o duplo.csv
```

## 5. Cómo se interpreta el precio

Los comercios escriben los precios de muchas maneras. El normalizador entiende:

| Texto en la web | Resultado | Moneda |
| --- | --- | --- |
| `1.299,00 €` | 1299.00 | EUR |
| `19,99 EUR` | 19.99 | EUR |
| `$12.50` | 12.50 | USD |
| `1 200,50 €` | 1200.50 | EUR |

Regla práctica: si aparecen la coma y el punto, el último es el separador decimal; si solo aparece uno, lo decide el número de decimales.

## 6. Añadir una tienda nueva

1. Abre `stores.json`.
2. Copia un bloque de tienda y cambia `id`, `name`, `country` y `search_url`.
3. Averigua el parámetro de búsqueda: entra en la web, busca «peluche» y mira la URL. Si dice `?q=peluche`, usa `"query_param": "q"`.
4. Comprueba con `python3 toy_search.py "peluche" --stores TU_ID --format md`.
5. Si no salen productos, abre la web, pulsa **F12**, pestaña **Elementos**, mira el HTML de una tarjeta y rellena `selectors`: `card`, `title`, `price`, `link` e `image`.

Ejemplo:

```json
"selectors": {
  "card": "article.producto",
  "title": "h2",
  "price": "span.precio",
  "link": "a[href]",
  "image": "img[src]"
}
```

## 7. Probar sin internet

```bash
python3 -m http.server 8765 --bind 127.0.0.1   # terminal 1, desde la raíz
python3 toy_search.py juguetes --config tests/stores.local.json --delay 0
```

La tienda falsa `demo_local` devuelve 4 productos de ejemplo. Sirve para comprobar que la instalación funciona sin depender de webs externas.

## 8. Versión para Windows (.NET)

Necesitas el [SDK de .NET 10](https://dotnet.microsoft.com/download). Desde el **Símbolo del sistema** o **PowerShell**, en la carpeta del proyecto:

```bat
dotnet build ToySearch.Net\ToySearch.Net.csproj
dotnet run --project ToySearch.Net\ToySearch.Net.csproj -- "juguetes de madera" --format csv -o resultados.csv
```

Las opciones y formatos son los mismos que en Python. Para crear un ejecutable autocontenido:

```bat
dotnet publish ToySearch.Net\ToySearch.Net.csproj -c Release -r win-x64 --self-contained true -o publish
publish\buscar-juguetes.exe "peluches" --sort price
```

El lanzador `buscar-juguetes.bat` ejecuta `dotnet run` por ti.

## 9. Respetar las normas de cada web

Por defecto se lee el `/robots.txt` de cada dominio y se omiten las rutas prohibidas. Si una tienda bloquea el acceso, el programa muestra `[http] 403 ...` y sigue con las demás.

La opción `--no-robots` existe solo en entornos controlados o en páginas propias. Úsala **únicamente** cuando tengas permiso del titular.

## 10. Ejercicios propuestos

1. Busca «bicis infantiles» y guarda el resultado en Markdown.
2. Añade una tienda de tu país a `stores.json` y cuenta cuántos productos extrae.
3. Compara los precios de un mismo juguete en tres tiendas con `--sort price`.
4. Crea un script que lea el CSV y calcule la media de precio por tienda.
5. Ejecuta la versión .NET con `--delay 2` y compara los resultados con Python.

## 11. Problemas habituales

| Síntoma | Causa probable | Solución |
| --- | --- | --- |
| `Sin productos extraíbles` | La web carga los datos con JavaScript | Prueba otra tienda o edita `selectors`. |
| `403` / `429` | Bloqueo temporal o demasiadas peticiones | Aumenta `--delay` y espera unos minutos. |
| `Muñeca` se ve mal en la terminal | Codificación de la consola | Usa `-o resultados.csv` y ábrelo con Excel. |
| `No encuentro stores.json` | Estás en otra carpeta | Usa `--config ruta/a/stores.json`. |
| Python no encuentra `requests` | Entorno virtual desactivado | Activa `.venv` e instala `requirements.txt`. |
