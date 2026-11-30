"""Cliente HTTP educado: robots.txt, retraso entre peticiones y reintentos."""

from __future__ import annotations

import sys
import time
from urllib.robotparser import RobotFileParser

import requests
from requests import Response


def log(message: str, quiet: bool = False) -> None:
    if not quiet:
        print(message, file=sys.stderr, flush=True)


class PoliteClient:
    def __init__(
        self,
        delay: float = 1.0,
        timeout: float = 15.0,
        retries: int = 2,
        user_agent: str = "BuscadorJuguetes/1.0 (+https://github.com/BENDER35/buscador-juguetes)",
        respect_robots: bool = True,
        quiet: bool = False,
    ) -> None:
        self.delay = max(0.0, delay)
        self.timeout = max(1.0, timeout)
        self.retries = max(0, retries)
        self.respect_robots = respect_robots
        self.quiet = quiet
        self.session = requests.Session()
        self.session.headers.update(
            {
                "User-Agent": user_agent,
                "Accept": "text/html,application/xhtml+xml",
            }
        )
        self._robots: dict[str, RobotFileParser | None] = {}
        self._last_request: dict[str, float] = {}

    def _origin(self, url: str) -> str:
        parts = url.split("/")
        return "://".join(parts[:3]) if len(parts) >= 3 else url

    def allowed(self, url: str) -> bool:
        if not self.respect_robots:
            return True
        origin = self._origin(url)
        if origin not in self._robots:
            parser: RobotFileParser | None = RobotFileParser()
            try:
                response = self.session.get(
                    f"{origin}/robots.txt", timeout=self.timeout, headers=self.session.headers
                )
                if response.status_code >= 400:
                    parser = None
                else:
                    parser.parse(response.text.splitlines())
            except requests.RequestException:
                parser = None
            self._robots[origin] = parser
        parser = self._robots[origin]
        return True if parser is None else parser.can_fetch(self.session.headers["User-Agent"], url)

    def _throttle(self, url: str) -> None:
        if self.delay <= 0:
            return
        origin = self._origin(url)
        elapsed = time.monotonic() - self._last_request.get(origin, 0.0)
        if elapsed < self.delay:
            time.sleep(self.delay - elapsed)
        self._last_request[origin] = time.monotonic()

    def get(self, url: str, extra_headers: dict[str, str] | None = None) -> Response | None:
        if not self.allowed(url):
            log(f"[robots] Omitido por robots.txt: {url}", self.quiet)
            return None
        for attempt in range(self.retries + 1):
            self._throttle(url)
            try:
                response = self.session.get(
                    url, timeout=self.timeout, headers=extra_headers or None
                )
                if response.status_code == 200:
                    return response
                if response.status_code in (403, 429) or response.status_code >= 500:
                    log(
                        f"[http] {response.status_code} en {url} (intento {attempt + 1}/{self.retries + 1})",
                        self.quiet,
                    )
                    if attempt < self.retries:
                        time.sleep(2**attempt * self.delay)
                        continue
                else:
                    log(f"[http] {response.status_code} en {url}", self.quiet)
                return None
            except requests.RequestException as exc:
                log(f"[http] Error en {url}: {exc}", self.quiet)
                if attempt < self.retries:
                    time.sleep(2**attempt * self.delay)
        return None
