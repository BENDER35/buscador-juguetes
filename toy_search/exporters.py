"""Exportadores de resultados a JSON, CSV, Markdown y tabla de terminal."""

from __future__ import annotations

import csv
import json
from io import StringIO

from .models import Product

_FIELDS = ["store", "title", "price", "currency", "url", "rating", "image", "description", "scraped_at"]


def to_json(products: list[Product], query: str) -> str:
    return json.dumps(
        {"query": query, "count": len(products), "products": [p.to_dict() for p in products]},
        ensure_ascii=False,
        indent=2,
    )


def to_csv(products: list[Product]) -> str:
    buffer = StringIO()
    writer = csv.DictWriter(buffer, fieldnames=_FIELDS, extrasaction="ignore")
    writer.writeheader()
    for product in products:
        writer.writerow(product.to_dict())
    return buffer.getvalue()


def to_markdown(products: list[Product], query: str) -> str:
    lines = [f"# Resultados para “{query}”", "", f"**{len(products)} productos**", ""]
    lines.append("| Tienda | Producto | Precio | Enlace |")
    lines.append("| --- | --- | ---: | --- |")
    for product in products:
        price = "—" if product.price is None else f"{product.price:.2f} {product.currency}".strip()
        title = product.title.replace("|", "\\|")[:90]
        lines.append(f"| {product.store} | {title} | {price} | [ver]({product.url}) |")
    return "\n".join(lines) + "\n"


def to_table(products: list[Product], limit: int = 40) -> str:
    if not products:
        return "Sin resultados. Prueba otra búsqueda o revisa los avisos anteriores."
    rows = [product.to_dict() for product in products[:limit]]
    store_w = max(len("TIENDA"), *(len(str(r["store"])) for r in rows))
    title_w = max(len("PRODUCTO"), *(len(str(r["title"])) for r in rows))
    title_w = min(title_w, 70)
    price_w = 16
    header = (
        f"{'TIENDA':<{store_w}}  {'PRODUCTO':<{title_w}}  {'PRECIO':<{price_w}}  ENLACE"
    )
    lines = [header, "-" * len(header)]
    for row in rows:
        price = "—" if row["price"] is None else f"{row['price']:.2f} {row['currency']}".strip()
        lines.append(
            f"{row['store']:<{store_w}}  {str(row['title'])[:title_w]:<{title_w}}  "
            f"{price:<{price_w}}  {row['url'][:70]}"
        )
    if len(products) > limit:
        lines.append(f"... y {len(products) - limit} resultados más (usa --output para ver todos).")
    return "\n".join(lines)
