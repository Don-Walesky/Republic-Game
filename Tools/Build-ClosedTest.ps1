param([Parameter(Mandatory)][string]$Godot)
$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    $out = Join-Path $PWD 'artifacts/linux-arm64'
    dotnet publish src/Republic.Server -c Release -r linux-arm64 --self-contained true -o $out
    if ($LASTEXITCODE) { throw 'ARM64 publish failed' }
    $web = Join-Path $out 'wwwroot'
    New-Item -ItemType Directory -Path $web -Force | Out-Null
    & $Godot --headless --path client/godot --import
    if ($LASTEXITCODE) { throw 'Godot import failed' }
    & $Godot --headless --path client/godot --export-release Web (Join-Path $web 'index.html')
    if ($LASTEXITCODE) { throw 'Godot export failed' }
    foreach ($name in 'index.html','index.js','index.wasm','index.side.wasm','index.pck') {
        if ((Get-Item (Join-Path $web $name)).Length -lt 1024) { throw "Incomplete export of $name" }
    }
    Copy-Item Tools/arm64/backup.sh $out
    Copy-Item Tools/arm64 $out -Recurse -Force
    tar -czf artifacts/republic-linux-arm64.tgz -C $out .
    if ($LASTEXITCODE) { throw 'Packaging failed' }
} finally {
    Pop-Location
}
