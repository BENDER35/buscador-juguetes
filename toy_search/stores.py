"""Carga y uso del catálogo configurable de tiendas."""

from __future__ import annotations

import json
from dataclasses import dataclass, field
from pathlib import Path
from typing import Any
from urllib.parse import parse_qsl, urlencode, urlsplit, urlunsplit


@dataclass
class Store:
    id: str
    name: str
    country: str
    search_url: str
    query_param: str = "q"
    page_param: str = "page"
    page_start: int = 1
    enabled: bool = True
    currency_hint: str = ""
    selectors: dict[str, str] = field(default_factory=dict)
    headers: dict[str, str] = field(default_factory=dict)

    def search_url_for(self, query: str, page: int = 1) -> str:
        parts = urlsplit(self.search_url)
        params = dict(parse_qsl(parts.query, keep_blank_values=True))
        params[self.query_param] = query
        if page > self.page_start:
            params[self.page_param] = str(page)
        return urlunsplit(
            (parts.scheme, parts.netloc, parts.path, urlencode(params), parts.fragment)
        )


@dataclass
class Catalog:
    stores: list[Store]

    def selected(self, include: list[str] | None, exclude: list[str] | None) -> list[Store]:
        result = [store for store in self.stores if store.enabled]
        if include:
            wanted = {item.strip().lower() for item in include if item.strip()}
            result = [store for store in result if store.id.lower() in wanted]
        if exclude:
            unwanted = {item.strip().lower() for item in exclude if item.strip()}
            result = [store for store in result if store.id.lower() not in unwanted]
        return result


def load_catalog(path: str | Path) -> Catalog:
    data: dict[str, Any] = json.loads(Path(path).read_text(encoding="utf-8"))
    defaults = data.get("defaults", {})
    default_headers = defaults.get("headers", {})
    stores: list[Store] = []
    for entry in data.get("stores", []):
        headers = dict(default_headers)
        headers.update(entry.get("headers", {}))
        stores.append(
            Store(
                id=str(entry["id"]),
                name=str(entry.get("name", entry["id"])),
                country=str(entry.get("country", "")),
                search_url=str(entry["search_url"]),
                query_param=str(entry.get("query_param", defaults.get("query_param", "q"))),
                page_param=str(entry.get("page_param", defaults.get("page_param", "page"))),
                page_start=int(entry.get("page_start", defaults.get("page_start", 1))),
                enabled=bool(entry.get("enabled", True)),
                currency_hint=str(entry.get("currency_hint", "")),
                selectors=dict(entry.get("selectors", {})),
                headers=headers,
            )
        )
    return Catalog(stores=stores)
