"""Extracción de productos desde HTML con JSON-LD, microdatos y selectores."""

from __future__ import annotations

import json
import re
from typing import Any, Iterable
from urllib.parse import urljoin

from bs4 import BeautifulSoup, UnicodeDammit

from .models import Product

_CURRENCY_SYMBOLS = {"€": "EUR", "$": "USD", "£": "GBP", "¥": "JPY"}
_NUM_RE = re.compile(r"\d[\d.,\s\u00a0]*")


def parse_price(raw: Any, currency_hint: str = "") -> tuple[float | None, str]:
    """Convierte precios como '1.299,00 €', '$19.99' o '19,99 EUR'."""
    if raw is None:
        return None, currency_hint
    if isinstance(raw, (int, float)):
        return float(raw), currency_hint

    text = str(raw).strip()
    if not text:
        return None, currency_hint

    currency = ""
    for symbol, code in _CURRENCY_SYMBOLS.items():
        if symbol in text:
            currency = code
            break
    if not currency:
        match = re.search(r"\b(EUR|USD|GBP|MXN|COP|ARS|CLP)\b", text, re.I)
        if match:
            currency = match.group(1).upper()

    match = _NUM_RE.search(text)
    if not match:
        return None, currency or currency_hint
    number = match.group(0).replace("\u00a0", "").replace(" ", "")

    if "," in number and "." in number:
        decimal_sep = "," if number.rfind(",") > number.rfind(".") else "."
        thousands_sep = "." if decimal_sep == "," else ","
        number = number.replace(thousands_sep, "").replace(decimal_sep, ".")
    elif "," in number:
        number = number.replace(".", "")
        if len(number) - number.rfind(",") - 1 == 2:
            number = number.replace(",", ".")
        else:
            number = number.replace(",", "")
    elif "." in number:
        parts = number.split(".")
        if len(parts) > 2 or len(parts[-1]) == 3:
            number = number.replace(".", "")
        # '19.99' se deja tal cual; '1.299' se interpreta como millar.

    try:
        return float(number), currency or currency_hint
    except ValueError:
        return None, currency or currency_hint


def _iter_dicts(obj: Any) -> Iterable[dict]:
    if isinstance(obj, dict):
        yield obj
        for value in obj.values():
            yield from _iter_dicts(value)
    elif isinstance(obj, list):
        for value in obj:
            yield from _iter_dicts(value)


def _types(node: dict) -> set[str]:
    value = node.get("@type", "")
    if isinstance(value, str):
        return {value.lower()}
    if isinstance(value, list):
        return {str(item).lower() for item in value}
    return set()


def _first_text(node: dict, *keys: str) -> str:
    for key in keys:
        value = node.get(key)
        if isinstance(value, str) and value.strip():
            return value.strip()
    return ""


def _first_image(node: dict) -> str:
    value = node.get("image")
    if isinstance(value, str):
        return value
    if isinstance(value, list) and value:
        return _first_image({"image": value[0]})
    if isinstance(value, dict):
        return _first_text(value, "url", "@id")
    return ""


def _offer_info(node: dict) -> tuple[float | None, str]:
    offers = node.get("offers")
    if isinstance(offers, list):
        offers = offers[0] if offers else {}
    if not isinstance(offers, dict):
        offers = {}
    price = offers.get("price", offers.get("lowPrice", offers.get("priceSpecification")))
    if isinstance(price, dict):
        price = price.get("value")
    currency = str(offers.get("priceCurrency", "")).upper()
    value, detected = parse_price(price, currency)
    return value, detected


def _from_node(node: dict, base_url: str, store: str, currency_hint: str) -> Product | None:
    title = _first_text(node, "name", "title")
    if not title:
        return None
    raw_url = _first_text(node, "url", "@id")
    url = urljoin(base_url, raw_url) if raw_url else base_url
    price, currency = _offer_info(node)
    rating_raw = node.get("aggregateRating", {})
    rating = None
    if isinstance(rating_raw, dict):
        try:
            rating = float(rating_raw.get("ratingValue"))
        except (TypeError, ValueError):
            rating = None
    return Product(
        store=store,
        title=title[:300],
        url=url,
        price=price,
        currency=currency or currency_hint,
        image=urljoin(base_url, _first_image(node)),
        rating=rating,
        description=_first_text(node, "description")[:500],
    )


def _extract_jsonld(soup: BeautifulSoup, base_url: str, store: str, hint: str) -> list[Product]:
    results: list[Product] = []
    for script in soup.find_all("script", type=lambda t: t and "ld+json" in t.lower()):
        raw = script.string or script.get_text() or ""
        try:
            data = json.loads(raw)
        except (json.JSONDecodeError, TypeError):
            continue
        for node in _iter_dicts(data):
            node_types = _types(node)
            is_product = bool(node_types & {"product", "productgroup"})
            is_offer_with_name = "offer" in node_types and bool(node.get("name"))
            if not (is_product or is_offer_with_name):
                continue
            product = _from_node(node, base_url, store, hint)
            if product:
                results.append(product)
    return results


def _extract_microdata(soup: BeautifulSoup, base_url: str, store: str, hint: str) -> list[Product]:
    results: list[Product] = []
    nodes = soup.select(
        '[itemtype*="schema.org/Product"], [itemtype*="schema.org/ProductGroup"]'
    )
    for node in nodes:
        name_el = node.select_one('[itemprop="name"]')
        title = name_el.get("content", "").strip() if name_el else ""
        if not title and name_el:
            title = name_el.get_text(" ", strip=True)
        if not title:
            continue
        link = node.select_one('a[itemprop="url"][href], a[href]')
        url = urljoin(base_url, link.get("href", "")) if link else base_url
        price_el = node.select_one('[itemprop="price"], [itemprop="lowPrice"]')
        raw_price = ""
        if price_el:
            raw_price = price_el.get("content", "") or price_el.get_text(" ", strip=True)
        price, currency = parse_price(raw_price, hint)
        currency_el = node.select_one('[itemprop="priceCurrency"]')
        if currency_el:
            currency = (currency_el.get("content", "") or currency_el.get_text(strip=True)).upper() or currency
        image_el = node.select_one('[itemprop="image"]')
        image = ""
        if image_el:
            image = image_el.get("content", "") or image_el.get("src", "") or image_el.get_text(strip=True)
        results.append(
            Product(
                store=store,
                title=title[:300],
                url=url,
                price=price,
                currency=currency,
                image=urljoin(base_url, image) if image else "",
                description=node.get_text(" ", strip=True)[:500],
            )
        )
    return results


def _extract_selectors(
    soup: BeautifulSoup, selectors: dict, base_url: str, store: str, hint: str
) -> list[Product]:
    card_sel = selectors.get("card")
    if not card_sel:
        return []
    results: list[Product] = []
    for card in soup.select(card_sel):
        title_el = card.select_one(selectors.get("title", "")) if selectors.get("title") else None
        title = title_el.get_text(" ", strip=True) if title_el else ""
        if not title:
            continue
        price_el = card.select_one(selectors["price"]) if selectors.get("price") else None
        raw_price = price_el.get("content", "") if price_el else ""
        if price_el:
            raw_price = raw_price or price_el.get_text(" ", strip=True)
        price, currency = parse_price(raw_price, hint)
        link = card.select_one(selectors["link"]) if selectors.get("link") else card.select_one("a[href]")
        url = urljoin(base_url, link.get("href", "")) if link else base_url
        image_el = card.select_one(selectors["image"]) if selectors.get("image") else card.select_one("img[src]")
        image = ""
        if image_el:
            image = image_el.get("src") or image_el.get("data-src") or ""
        results.append(
            Product(
                store=store,
                title=title[:300],
                url=url,
                price=price,
                currency=currency,
                image=urljoin(base_url, image) if image else "",
            )
        )
    return results


def extract_products(
    html: str | bytes,
    base_url: str,
    store: str,
    currency_hint: str = "",
    selectors: dict | None = None,
) -> list[Product]:
    """Combina las tres estrategias y elimina duplicados por URL."""
    if isinstance(html, bytes):
        html = UnicodeDammit(html).unicode_markup or html.decode("utf-8", errors="replace")
    soup = BeautifulSoup(html, "html.parser")
    found: list[Product] = []
    found.extend(_extract_jsonld(soup, base_url, store, currency_hint))
    found.extend(_extract_microdata(soup, base_url, store, currency_hint))
    if selectors:
        found.extend(_extract_selectors(soup, selectors or {}, base_url, store, currency_hint))

    seen: set[str] = set()
    unique: list[Product] = []
    for product in found:
        key = product.url.split("?")[0].rstrip("/") or product.title
        if key in seen:
            continue
        seen.add(key)
        unique.append(product)
    return unique
