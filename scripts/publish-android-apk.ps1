<#
.SYNOPSIS
    Genera un APK de Release firmado para pruebas locales rapidas en Android.

.DESCRIPTION
    Publica el proyecto app/app.csproj para net10.0-android en configuracion
    Release con AndroidPackageFormat=apk y AndroidKeyStore=false (se firma con
    el keystore de depuracion local, suficiente para instalar y probar en un
    dispositivo). El APK resultante se copia como
    tUtils-yyyyMMdd-HHmmss.apk dentro de artifacts/android.

.PARAMETER OutputDirectory
    Carpeta donde guardar el APK generado. Si es relativa, se resuelve desde la
    raiz del repositorio. Por defecto: artifacts/android.
#>
[CmdletBinding()]
param(
    [string]$OutputDirectory = 'artifacts\android'
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$projectPath = Join-Path $repoRoot 'app\app.csproj'

if (-not (Test-Path -LiteralPath $projectPath -PathType Leaf)) {
    throw "No se encontro el proyecto: $projectPath"
}

if ([System.IO.Path]::IsPathRooted($OutputDirectory)) {
    $outputPath = $OutputDirectory
} else {
    $outputPath = Join-Path $repoRoot $OutputDirectory
}

$publishDir = Join-Path $repoRoot 'app\bin\Release\net10.0-android\publish'

Write-Host 'Publicando APK de Android en modo Release...' -ForegroundColor Cyan

# Elimina APKs de una publicacion anterior para no confundirlos con el nuevo.
if (Test-Path -LiteralPath $publishDir) {
    Get-ChildItem -LiteralPath $publishDir -Filter '*.apk' -File | Remove-Item -Force
}

& dotnet publish $projectPath `
    -f net10.0-android `
    -c Release `
    '-p:AndroidPackageFormat=apk' `
    '-p:AndroidKeyStore=false'

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish fallo con codigo de salida $LASTEXITCODE."
}

$signedApk = Get-ChildItem -LiteralPath $publishDir -Filter '*-Signed.apk' -File -ErrorAction SilentlyContinue |
    Sort-Object LastWriteTime -Descending |
    Select-Object -First 1

if ($null -eq $signedApk) {
    throw "No se encontro el APK firmado (*-Signed.apk) en: $publishDir"
}

New-Item -ItemType Directory -Path $outputPath -Force | Out-Null

# Genera un nombre unico con la fecha y hora actuales.
do {
    $timestamp = (Get-Date).ToString('yyyyMMdd-HHmmss', [System.Globalization.CultureInfo]::InvariantCulture)
    $targetPath = Join-Path $outputPath "tUtils-$timestamp.apk"
    if (Test-Path -LiteralPath $targetPath) {
        Start-Sleep -Milliseconds 500
    }
} while (Test-Path -LiteralPath $targetPath)

Copy-Item -LiteralPath $signedApk.FullName -Destination $targetPath

$file = Get-Item -LiteralPath $targetPath
$sizeMb = [math]::Round($file.Length / 1MB, 2)

Write-Host ''
Write-Host 'APK generado correctamente:' -ForegroundColor Green
Write-Host "  $($file.FullName)"
Write-Host "  Tamano: $sizeMb MB"
Write-Host "  Origen: $($signedApk.FullName)"
Write-Host ''
Write-Host 'Para instalarlo en un dispositivo conectado por USB:'
Write-Host "  adb install -r `"$($file.FullName)`""
