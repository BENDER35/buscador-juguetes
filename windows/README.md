# Windows — buscador juguetes

Versión Windows de este repo.

- Proyecto .NET (Windows): `ToySearch.Net/ToySearch.Net.csproj`
- Lanzador/es en raíz: `buscar-juguetes.bat`
- Programa Python: `toy_search.py`

Uso:

```powershell
 powershell -ExecutionPolicy Bypass -File windows\buscador-juguetes.ps1 --list
 windows\buscador-juguetes.cmd
```

El lanzador detecta .exe publicado, proyecto .NET, lanzador PowerShell/CMD de la raíz, Python, Java o shell vía WSL (ver PLATAFORMAS.md).
