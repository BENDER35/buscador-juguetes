# Mirror Status
- GitHub: https://github.com/BENDER35/busq_juginf_7000
- GitLab: https://gitlab.com/BENDER_5000/busq_juginf_7000

This project is mirrored between GitHub and GitLab for backup and accessibility.


Herramienta de línea de comandos que busca juguetes en un **catálogo configurable** de tiendas, supermercados e hipermercados, y devuelve resultados normalizados (tienda, producto, precio, moneda, enlace, imagen y valoración).

Existen **dos implementaciones equivalentes**:

| Implementación | Archivo de entrada | Requisito |
| --- | --- | --- |
| Python 3 | `toy_search.py` | Python 3.10+ y `pip install -r requirements.txt` |
| .NET para Windows | `ToySearch.Net/ToySearch.Net.csproj` | .NET 10 SDK o Runtime |

> **Importante sobre «todas las tiendas»**: no existe un registro universal ni una API pública común de todos los comercios. El proyecto incluye un catálogo inicial de 16 tiendas (España, EE. UU. y México) y está diseñado para ampliarse/editarse en `stores.json`. Además, muchos sitios cambian sus Plantillas o bloquean consultas automatizadas: el buscador respeta `robots.txt` y muestra avisos cuando una tienda no devuelve datos.

## Características

- Búsqueda en varias tiendas con un único comando.
- Extracción semántica: **JSON-LD** (schema.org/Product), **microdatos** y **selectores CSS configurables** por tienda.
- Normalización de precios europeos y anglosajones (`1.299,00 €`, `19,99 EUR`, `$12.50`).
- Filtros por precio, ordenación y exportación a **tabla**, **JSON**, **CSV** y **Markdown**.
- Cortesía con los servidores: retraso entre peticiones, reintentos con retroceso exponencial, `User-Agent` identificable y respeto a `robots.txt` (desactivable de forma explícita y bajo tu responsabilidad).
- Prueba local sin internet incluida en `tests/`.
- Mirror automático bidireccional GitHub ↔ GitLab mediante deploy keys.

## Inicio rápido

### Python

```bash
python3 -m venv .venv
source .venv/bin/activate          # Windows: .venv\Scripts\activate
pip install -r requirements.txt

python3 toy_search.py --list-stores
python3 toy_search.py "juguetes de madera" --max-pages 2 --sort price --format csv -o resultados.csv
python3 toy_search.py "peluches" --stores amazon_es,carrefour_es --max-price 30
```

### .NET en Windows

```bat
dotnet build ToySearch.Net\ToySearch.Net.csproj
dotnet run --project ToySearch.Net\ToySearch.Net.csproj -- juguetes de madera --max-pages 2 --format csv -o resultados.csv
```

También está el lanzador `buscar-juguetes.bat`. Para generar un ejecutable autocontenido:

```bat
dotnet publish ToySearch.Net\ToySearch.Net.csproj -c Release -r win-x64 --self-contained true -o publish
publish\buscar-juguetes.exe "peluches" --format md
```

### Prueba sin conexión

```bash
python3 -m http.server 8765 --bind 127.0.0.1     # en otra terminal, desde la raíz del repo
python3 toy_search.py juguetes --config tests/stores.local.json --delay 0
dotnet run --project ToySearch.Net/ToySearch.Net.csproj -- juguetes --config tests/stores.local.json --delay 0
```

La tienda ficticia `demo_local` devuelve 4 productos de ejemplo.

## Opciones principales

| Opción | Descripción |
| --- | --- |
| `--stores id,id` | Solo esas tiendas (ver `--list-stores`). |
| `--exclude-stores id,id` | Excluir tiendas. |
| `--max-pages N` | Páginas por tienda (por defecto 1). |
| `--limit N` | Máximo de resultados por tienda. |
| `--min-price` / `--max-price` | Filtro de precio. |
| `--sort store|price|title|rating` | Orden de salida. |
| `--format table|json|csv|md` | Formato de salida. |
| `-o, --output archivo` | Guardar en archivo (CSV con BOM UTF-8 para Excel en Python). |
| `--delay`, `--timeout`, `--retries` | Ajustes de cortesía y robustez. |
| `--no-robots` | Omitir `robots.txt` (solo si tienes permiso). |

## Personalizar el catálogo

`stores.json` es la única fuente de verdad; ambas implementaciones lo leen. Cada entrada admite:

```json
{
  "id": "mi_tienda",
  "name": "Mi Tienda",
  "country": "ES",
  "search_url": "https://mi-tienda.es/buscar",
  "query_param": "q",
  "page_param": "page",
  "page_start": 1,
  "enabled": true,
  "currency_hint": "EUR",
  "selectors": {
    "card": "div.producto",
    "title": "h3",
    "price": "span.precio",
    "link": "a[href]",
    "image": "img[src]"
  }
}
```

Si el sitio publica JSON-LD o microdatos, los `selectors` son opcionales. Consulta la guía didáctica para aprender a encontrarlos con las herramientas del navegador.

## Aviso legal y límites

- Este proyecto es **educativo**: no elude accesos, CAPTCHAs ni sistemas anti-bot.
- Consulta siempre los términos de servicio de cada web y su `robots.txt`.
- Los precios shown son los que publica el HTML en el momento de la consulta; pueden no coincidir con el carrito.
- No se responsabiliza del uso comercial de los datos obtenidos.

## Espejo (mirror) GitHub ↔ GitLab

- GitHub: `https://github.com/BENDER35/buscador-juguetes`
- GitLab: `https://gitlab.com/BENDER_5000/buscador-juguetes`

Mecánica: GitHub Actions empuja las ramas/etiquetas a GitLab y un pipeline de GitLab CI las empuja de vuelta a GitHub. Se usan **deploy keys con permiso de escritura** (`GITLAB_DEPLOY_KEY` como secreto de GitHub; `GITHUB_DEPLOY_KEY` como variable enmascarada de GitLab). Como se empujan las mismas referencias Git, no se crean commits nuevos y no hay bucles infinitos.

Comprueba el estado en cualquier momento:

```bash
bash verify_mirror.sh
```

## Documentación

- [Guía didáctica en español](docs/GUIA_DIDACTICA_ES.md)
- [Guide in English](docs/GUIDE_EN.md)
- [Guía didáctica n'asturianu (bable)](docs/GUIA_DIDACTICA_AST.md)
- [Licencia MIT](LICENSE)

## Releases

Los paquetes ZIP de cada versión se publican en la pestaña *Releases* de GitHub y en *Releases* de GitLab.


## Uso en Windows

- **WSL2 (recomendado):** `wsl --install`, después abre Ubuntu y ejecuta los scripts `.sh` como en Linux.
- **PowerShell nativo:** los scripts de espejo tienen versión `.ps1` en `scripts/`:

```powershell
$env:GITLAB_TOKEN = "tu-token-de-gitlab"
.\scripts\mirror-to-gitlab.ps1
$env:GH_TOKEN = "tu-token-de-github"
.\scripts\mirror-to-github.ps1
```

- Si el script principal solo existe en Bash, ejecútalo desde WSL o Git Bash.


## Uso en Android

- **Termux (recomendado):** instala Termux desde F-Droid y ejecuta `pkg update && pkg install git openssh`; después clona el repositorio con `git clone <url>`.
- **Scripts de espejo para Termux:** están en `scripts/` con el sufijo `.termux.sh`:

```bash
export GITLAB_TOKEN="tu-token-de-gitlab"
./scripts/mirror-to-gitlab.termux.sh
export GH_TOKEN="tu-token-de-github"
./scripts/mirror-to-github.termux.sh
```

- Los scripts `.sh` originales también funcionan en Termux. Si alguna herramienta requiere escritorio, usa `proot-distro install ubuntu`.


## Versión Windows (.NET)

El espejo también está implementado en C#/.NET 10 en `dotnet/MirrorNet`:

```powershell
cd dotnet\MirrorNet
dotnet publish -c Release -r win-x64 --self-contained false
$env:GITLAB_TOKEN = "tu-token-de-gitlab"
.\bin\Release\net10.0\win-x64\publish\MirrorNet.exe --to=gitlab
$env:GH_TOKEN = "tu-token-de-github"
.\bin\Release\net10.0\win-x64\publish\MirrorNet.exe --to=github
```

Los repositorios de destino ya vienen configurados en `mirror.json`; también puedes indicarlos con `--repo=owner/name.git`.

<!-- PLATAFORMAS:INICIO -->
## Plataformas: Windows · Android (APK) · Termux y espejo GitHub <-> GitLab

| Plataforma | Versión en este repo | Uso |
|---|---|---|
| Linux | Programa principal del repo (`toy_search.py`) | Ejecuta el programa como indica el README principal |
| Windows | `windows/buscador-juguetes.cmd` / `windows/buscador-juguetes.ps1`, o el proyecto .NET: `ToySearch.Net/ToySearch.Net.csproj` | `powershell -ExecutionPolicy Bypass -File windows\buscador-juguetes.ps1 --list` · `windows\buscador-juguetes.cmd` |
| Android (APK) | `android/buscador-juguetes.apk` (WebView + puente a Termux) | Instala el APK y pulsa «Ejecutar en Termux» (requiere Termux de F-Droid) |
| Termux | `termux/buscador-juguetes.sh` | `bash termux/buscador-juguetes.sh --install` · `bash termux/buscador-juguetes.sh --list` · `bash termux/buscador-juguetes.sh --run 1` |

- **Espejo bidireccional automático:** GitHub: https://github.com/BENDER35/buscador-juguetes · GitLab: https://gitlab.com/BENDER_5000/buscador-juguetes
- GitLab → GitHub: *push mirror* nativo de GitLab (Settings → Repository → Mirroring) + respaldo `mirror-pull-gitlab.yml`.
- GitHub → GitLab: workflow `mirror-to-gitlab.yml` + `scripts/mirror.sh --to gitlab` (sin `--force`; si diverge, avisa).
- Verificar sin escribir: `bash scripts/mirror.sh --to gitlab --verify` y `bash scripts/mirror.sh --to github --verify`.
- Detalle completo y comandos de compilación: [`PLATAFORMAS.md`](PLATAFORMAS.md).
<!-- PLATAFORMAS:FIN -->

---

## Versión para Linux de bajos recursos / equipos antiguos (release aparte)

Se publica una release separada **`v2026.12.20-lowres`** pensada para equipos con pocos recursos o hardware antiguo.

### Artefactos (según el proyecto)
- `*-linux-portable.zip` / `.tar.gz`: paquete portable para Linux (scripts/JAR/binarios incluidos cuando aplica).
- `*_all.deb` / `*_amd64.deb`: paquete Debian/Ubuntu.
- `*-windows-x64.zip`: ejecutable/paquete para Windows x64 (cuando aplica).
- `*-linux-x64.zip`, `*-linux-arm64.zip`, `*-linux-armhf.zip`: binarios Linux (cuando aplica).
- `*.jar`: ejecutable Java (requiere JRE 8+), opción ligera para equipos antiguos.

### Recomendaciones para equipos antiguos / bajos recursos
- Preferir el binario/script/ JAR más simple (menor RAM/CPU).
- En Linux usar `.deb` o el paquete portable `.tar.gz`.
- Evitar modos con historial completo o ejecución paralela masiva; usar opciones de límite cuando existan.
- No requiere GPU ni servicios en segundo plano.
