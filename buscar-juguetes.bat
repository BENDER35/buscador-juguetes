@echo off
REM Lanzador para Windows. Requiere .NET 10 SDK o Runtime instalado.
dotnet run --project "%~dp0ToySearch.Net\ToySearch.Net.csproj" -- %*
