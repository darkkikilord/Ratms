<#
  Ratms — Ver los ESCENARIOS sin abrir Unity (0.90).

  Compila con csc (Visual Studio) los dibujos de Assets/Scripts/World/Scenery
  y un visor, y saca cada ambiente a PNG en AutoTest\Escenarios:
    esc_<Ambiente>_0.png   cámara a la izquierda
    esc_<Ambiente>_1.png   cámara 14 u a la derecha (para ver el parallax)
  Tarda unos segundos. La raya rosa es una rata de referencia (0,29 × 0,77 u).

  Uso (desde la raíz del repo):
    powershell -ExecutionPolicy Bypass -File tools\ver-escenarios.ps1
    powershell -ExecutionPolicy Bypass -File tools\ver-escenarios.ps1 -Solo Bar
#>
param([string]$Solo = "")
$ErrorActionPreference = "Stop"
$repo = Split-Path -Parent $PSScriptRoot
$csc = 'C:\Program Files\Microsoft Visual Studio\2022\Community\MSBuild\Current\Bin\Roslyn\csc.exe'
if (-not (Test-Path $csc)) { Write-Host "No encuentro csc.exe de Visual Studio."; exit 2 }
$out = Join-Path $repo "AutoTest\Escenarios"
New-Item -ItemType Directory -Force $out | Out-Null
$scen = Join-Path $repo "Assets\Scripts\World\Scenery"
# Lo que necesita el motor de Unity (fondo en vivo, partículas, texturas, pintor del mapa) no entra
$files = Get-ChildItem $scen -Filter *.cs | Where-Object { $_.Name -notin @('SceneryBackdrop.cs','SceneryAir.cs','SceneryTex.cs','SceneryPainter.cs') } | ForEach-Object { $_.FullName }
$files += (Join-Path $PSScriptRoot "escenarios\Visor.cs"), (Join-Path $PSScriptRoot "escenarios\Stubs.cs")
$exe = Join-Path $env:TEMP "ratms_visor_escenarios.exe"
& $csc -nologo -langversion:latest -optimize+ -nowarn:CS0162,CS0168,CS0219 "-out:$exe" -r:System.Drawing.dll @files
if ($LASTEXITCODE -ne 0) { Write-Host "!!! No compila"; exit 1 }
& $exe $out $Solo
Write-Host "PNG en $out"
