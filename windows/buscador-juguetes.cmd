@echo off
rem Lanzador Windows para buscador juguetes (delega en el .ps1 de esta carpeta)
setlocal
powershell -ExecutionPolicy Bypass -File "%~dp0buscador-juguetes.ps1" %*
exit /b %ERRORLEVEL%
