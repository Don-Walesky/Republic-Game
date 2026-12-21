$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    dotnet restore Republic.sln
    if ($LASTEXITCODE) { throw 'Restore failed' }
    dotnet build Republic.sln --configuration Release --no-restore
    if ($LASTEXITCODE) { throw 'Build failed' }
    dotnet test Republic.sln --configuration Release --no-build --collect:"XPlat Code Coverage"
    if ($LASTEXITCODE) { throw 'Tests failed' }
} finally {
    Pop-Location
}
