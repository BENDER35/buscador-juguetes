#!/usr/bin/env python3
"""Punto de entrada del buscador de juguetes.

Uso: python3 toy_search.py "juguetes de madera" --format csv -o resultados.csv
"""

from toy_search.cli import main

if __name__ == "__main__":
    raise SystemExit(main())
