#!/usr/bin/env pwsh
# Script para rodar a API — resolve o PATH do dotnet automaticamente
$env:PATH = "C:\Program Files\dotnet;$env:USERPROFILE\.dotnet\tools;" + $env:PATH
dotnet run --project src/CompraProgramada.API
