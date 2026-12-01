$ErrorActionPreference = "Stop"

Write-Host "== Restaurando paquetes ==" -ForegroundColor Cyan
dotnet restore .\ASUL.slnx

Write-Host "== Compilando solución ==" -ForegroundColor Cyan
dotnet build .\ASUL.slnx --no-restore

Write-Host "== Ejecutando pruebas ==" -ForegroundColor Cyan
dotnet test .\ASUL.slnx --no-build --logger "console;verbosity=normal"

Write-Host "== Proceso completado ==" -ForegroundColor Green
