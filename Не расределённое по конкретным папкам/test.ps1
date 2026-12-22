$ErrorActionPreference = "Stop"
dotnet test tests/NetIncident.Tests/NetIncident.Tests.csproj
if ($LASTEXITCODE -ne 0) { throw "Тесты завершились с ошибкой." }
