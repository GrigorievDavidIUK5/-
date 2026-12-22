$ErrorActionPreference = "Stop"

Write-Host "Starting PostgreSQL 18..."
docker compose up -d --wait
if ($LASTEXITCODE -ne 0) { throw "Docker Compose не смог запустить PostgreSQL." }

Write-Host "Restoring NuGet packages..."
dotnet restore NetIncident.sln
if ($LASTEXITCODE -ne 0) { throw "dotnet restore завершился с ошибкой." }

Write-Host "Building NetIncident and tests..."
dotnet build NetIncident.sln --no-restore
if ($LASTEXITCODE -ne 0) { throw "dotnet build завершился с ошибкой." }

Write-Host "Running automated tests..."
dotnet test tests/NetIncident.Tests/NetIncident.Tests.csproj --no-build
if ($LASTEXITCODE -ne 0) { throw "Тесты завершились с ошибкой." }

Write-Host "Opening http://localhost:5073 ..."
dotnet run --project NetIncident.csproj --no-build -- --urls http://localhost:5073
if ($LASTEXITCODE -ne 0) { throw "Веб-приложение завершилось с ошибкой." }
