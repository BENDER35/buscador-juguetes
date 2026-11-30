"""Modelos de datos del buscador de juguetes."""

from __future__ import annotations

from dataclasses import asdict, dataclass, field
from datetime import datetime, timezone


@dataclass
class Product:
    """Un resultado normalizado, sea cual sea la tienda de origen."""

    store: str
    title: str
    url: str
    price: float | None = None
    currency: str = ""
    image: str = ""
    rating: float | None = None
    description: str = ""
    scraped_at: str = field(
        default_factory=lambda: datetime.now(timezone.utc).isoformat(timespec="seconds")
    )

    def to_dict(self) -> dict:
        return asdict(self)
