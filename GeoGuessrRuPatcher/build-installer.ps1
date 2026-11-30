$ErrorActionPreference = 'Stop'
$ProjectDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $ProjectDir

$PublishDir = Join-Path $ProjectDir 'bin\Release\net8.0-windows\publish'
$OutputDir = Join-Path $ProjectDir 'Output'
$SetupPath = Join-Path $OutputDir 'GeoGuessrRuPatcher_Setup_1.0.2.exe'

# Удаляем старые артефакты, чтобы после ошибки не остался файл от прошлой сборки.
if (Test-Path $PublishDir) { Remove-Item -LiteralPath $PublishDir -Recurse -Force }
if (Test-Path $SetupPath) { Remove-Item -LiteralPath $SetupPath -Force }

$CompilerCandidates = @(
    (Get-Command 'ISCC.exe' -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source -First 1),
    (Join-Path ([Environment]::GetFolderPath('ProgramFilesX86')) 'Inno Setup 6\ISCC.exe'),
    (Join-Path ([Environment]::GetFolderPath('ProgramFiles')) 'Inno Setup 6\ISCC.exe')
) | Where-Object { $_ }

Write-Host '[1/2] Публикация приложения для Windows x64...' -ForegroundColor Cyan
dotnet publish '.\GeoGuessrRuPatcher.csproj' -c Release -r win-x64 --self-contained true `
    -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:DebugType=None -p:DebugSymbols=false -o $PublishDir
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish завершился с ошибкой.' }

$AppExe = Join-Path $PublishDir 'GeoGuessrRuPatcher.exe'
if (-not (Test-Path $AppExe)) { throw "После публикации не найден $AppExe" }

$Compiler = $CompilerCandidates | Where-Object { Test-Path $_ } | Select-Object -First 1
New-Item -ItemType Directory -Force -Path $OutputDir | Out-Null

if (-not $Compiler) {
    throw 'Не найден Inno Setup 6. Установите Inno Setup 6 и повторите запуск скрипта.'
}

Write-Host '[2/2] Сборка установщика...' -ForegroundColor Cyan
& $Compiler '.\GeoGuessrRuPatcher.iss'
if ($LASTEXITCODE -ne 0) { throw 'Компилятор Inno Setup завершился с ошибкой.' }

if (-not (Test-Path $SetupPath)) { throw "Установщик не найден после компиляции: $SetupPath" }
Write-Host "Готово: $SetupPath" -ForegroundColor Green
