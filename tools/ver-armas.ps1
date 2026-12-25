<#
  Ratms - Ver los ICONOS DEL ARSENAL sin abrir Unity (0.99.2).
  Compila la forja (IconForge + WeaponIcons) con csc y saca una lamina: AutoTest\Armas\iconos.png
  Uso (desde la raiz del repo):  powershell -ExecutionPolicy Bypass -File tools\ver-armas.ps1
#>
$ErrorActionPreference = "Stop"
$repo = Split-Path -Parent $PSScriptRoot
$csc = 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe'
if (-not (Test-Path $csc)) { Write-Host "No encuentro csc.exe de Visual Studio."; exit 2 }
$out = Join-Path $repo "AutoTest\Armas"
New-Item -ItemType Directory -Force $out | Out-Null
$m = Join-Path $repo "Assets\Scripts\Multiplayer"
# La lista de armas (enum WeaponId) se saca del menu de verdad: asi nunca se queda vieja
$src = Get-Content (Join-Path $m "WeaponsMenuUI.cs") -Raw -Encoding UTF8
$enum = [regex]::Match($src, '(?s)public enum WeaponId\s*\{.*?\n        \}').Value
$stub = Join-Path $env:TEMP "ratms_weaponid_stub.cs"
Set-Content $stub -Encoding UTF8 -Value ("namespace Ratms.Networking { public static class WeaponsMenuUI { " + $enum + " } }")
$exe = Join-Path $env:TEMP "ratms_visor_armas.exe"
& $csc -nologo -langversion:latest -optimize+ "-out:$exe" -r:System.Drawing.dll (Join-Path $m "IconForge.cs") (Join-Path $m "IconForge.Grit.cs") (Join-Path $m "WeaponIcons.Moabs28.cs") (Join-Path $m "WeaponIcons.Gore29.cs") (Join-Path $m "WeaponIcons.Gore30.cs") (Join-Path $m "WeaponIcons.Disasters28.cs") (Join-Path $m "WeaponIcons.Show28.cs") (Join-Path $m "WeaponIcons.cs") (Join-Path $m "WeaponIcons.Rest.cs") (Join-Path $m "WeaponIcons.Big0996.cs") (Join-Path $m "WeaponIcons.Air0920.cs") (Join-Path $m "WeaponIcons.Hand.cs") (Join-Path $m "WeaponIcons.Bomber28.cs") (Join-Path $m "WeaponIcons.Fleet28.cs") (Join-Path $PSScriptRoot "armas\VisorArmas.cs") (Join-Path $PSScriptRoot "escenarios\Stubs.cs") $stub
if ($LASTEXITCODE -ne 0) { Write-Host "!!! No compila"; exit 1 }
& $exe (Join-Path $out "iconos.png")
