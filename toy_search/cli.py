"""Interfaz de línea de comandos del buscador de juguetes."""

from __future__ import annotations

import argparse
import sys
from pathlib import Path

from .exporters import to_csv, to_json, to_markdown, to_table
from .extract import extract_products
from .http import PoliteClient, log
from .models import Product
from .stores import load_catalog

DEFAULT_CATALOG = Path(__file__).resolve().parent.parent / "stores.json"


def build_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(
        prog="buscar-juguetes",
        description="Busca juguetes infantiles en un catálogo configurable de tiendas "
        "y supermercados usando HTML semántico (JSON-LD, microdatos y selectores).",
        epilog="Ejemplo: python3 toy_search.py 'juguetes madera' --max-pages 2 --format csv -o resultados.csv",
    )
    parser.add_argument("query", nargs="*", help="Texto a buscar (entre comillas si tiene espacios).")
    parser.add_argument("--config", default=str(DEFAULT_CATALOG), help="Ruta a stores.json.")
    parser.add_argument("--stores", help="IDs de tiendas separados por comas (por defecto, todas).")
    parser.add_argument("--exclude-stores", help="IDs de tiendas a excluir separados por comas.")
    parser.add_argument("--list-stores", action="store_true", help="Lista el catálogo y sale.")
    parser.add_argument("--max-pages", type=int, default=1, help="Páginas por tienda (por defecto 1).")
    parser.add_argument("--limit", type=int, default=0, help="Máximo de resultados por tienda (0 = sin límite).")
    parser.add_argument("--min-price", type=float, default=None, help="Precio mínimo.")
    parser.add_argument("--max-price", type=float, default=None, help="Precio máximo.")
    parser.add_argument("--sort", choices=["store", "price", "title", "rating"], default="store")
    parser.add_argument("--format", choices=["table", "json", "csv", "md"], default="table")
    parser.add_argument("-o", "--output", help="Guarda la salida en un archivo.")
    parser.add_argument("--delay", type=float, default=1.0, help="Segundos entre peticiones a un mismo dominio.")
    parser.add_argument("--timeout", type=float, default=15.0, help="Timeout HTTP en segundos.")
    parser.add_argument("--retries", type=int, default=2, help="Reintentos ante errores temporales.")
    parser.add_argument("--user-agent", help="User-Agent personalizado.")
    parser.add_argument("--no-robots", action="store_true", help="No consultar robots.txt (usa con responsabilidad).")
    parser.add_argument("--quiet", action="store_true", help="Silencia los avisos por stderr.")
    return parser


def _split(value: str | None) -> list[str] | None:
    if not value:
        return None
    return [item.strip() for item in value.split(",") if item.strip()]


def main(argv: list[str] | None = None) -> int:
    args = build_parser().parse_args(argv)
    catalog = load_catalog(args.config)

    if args.list_stores:
        print(f"{'ID':<22} {'PAÍS':<5} {'TIENDA'}")
        for store in catalog.stores:
            print(f"{store.id:<22} {store.country:<5} {store.name}")
        return 0

    query = " ".join(args.query).strip()
    if not query:
        print("Error: indica un texto de búsqueda. Ejemplo: buscar-juguetes 'peluches'", file=sys.stderr)
        return 2

    stores = catalog.selected(_split(args.stores), _split(args.exclude_stores))
    if not stores:
        print("Error: no hay tiendas seleccionadas. Revisa --stores / --exclude-stores.", file=sys.stderr)
        return 2

    client = PoliteClient(
        delay=args.delay,
        timeout=args.timeout,
        retries=args.retries,
        user_agent=args.user_agent
        or "BuscadorJuguetes/1.0 (+https://github.com/BENDER35/buscador-juguetes)",
        respect_robots=not args.no_robots,
        quiet=args.quiet,
    )

    results: list[Product] = []
    for store in stores:
        log(f"→ {store.name} ({store.id})", args.quiet)
        found: list[Product] = []
        for page in range(1, max(1, args.max_pages) + 1):
            url = store.search_url_for(query, page)
            response = client.get(url, extra_headers=store.headers or None)
            if response is None:
                break
            page_products = extract_products(
                response.content, url, store.name, store.currency_hint, store.selectors
            )
            if not page_products:
                log(f"  Sin productos extraíbles en {url}", args.quiet)
                break
            found.extend(page_products)
            if args.limit and len(found) >= args.limit:
                found = found[: args.limit]
                break
        log(f"  {len(found)} productos", args.quiet)
        results.extend(found)

    if args.min_price is not None:
        results = [p for p in results if p.price is not None and p.price >= args.min_price]
    if args.max_price is not None:
        results = [p for p in results if p.price is not None and p.price <= args.max_price]

    if args.sort == "price":
        results.sort(key=lambda p: (p.price is None, p.price or 0))
    elif args.sort == "title":
        results.sort(key=lambda p: p.title.casefold())
    elif args.sort == "rating":
        results.sort(key=lambda p: (p.rating is None, -(p.rating or 0)))
    else:
        results.sort(key=lambda p: (p.store.casefold(), p.title.casefold()))

    if args.format == "json":
        output = to_json(results, query)
    elif args.format == "csv":
        output = to_csv(results)
    elif args.format == "md":
        output = to_markdown(results, query)
    else:
        output = to_table(results)

    if args.output:
        Path(args.output).write_text(output, encoding="utf-8")
        log(f"Guardado en {args.output} ({len(results)} resultados)", args.quiet)
    else:
        print(output)
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
