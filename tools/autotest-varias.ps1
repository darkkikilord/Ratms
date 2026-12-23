<#
  Ratms — Pasa VARIOS papeles de la prueba automática A LA VEZ (cada uno con su
  puerto), sobre la build que ya hay en AutoTest\Build. Resume los fallos al final.

    powershell -ExecutionPolicy Bypass -File tools\autotest-varias.ps1 -Roles local,trench,items
    ... -A 3        cuántos a la vez (por defecto 3: con más, los tiempos dejan de ser de fiar)
    ... -Exe ruta   otra build (p. ej. una versión antigua, de uno en uno: no entienden el puerto)
  "general" es la prueba sin papel. No usar para rendimiento ni para el mando (necesita el foco).
#>
param([string[]]$Roles, [int]$A = 3, [string]$Exe = "", [int]$TimeoutSeconds = 480, [int]$Width = 1280, [int]$Height = 720)
$auto = Join-Path (Split-Path -Parent $PSScriptRoot) "AutoTest"
if (-not $Exe) { $Exe = Join-Path $auto "Build\Ratms.exe" }
$Roles = @($Roles | ForEach-Object { $_ -split ',' } | Where-Object { $_ })
$base = Join-Path $auto ("Varias_" + (Get-Date -Format "yyyyMMdd_HHmmss"))
$run = @(); $next = 0
while ($next -lt $Roles.Count -or @($run | Where-Object { -not $_.P.HasExited }).Count -gt 0) {
    foreach ($r in $run) { if (-not $r.P.HasExited -and ((Get-Date) - $r.T).TotalSeconds -gt $TimeoutSeconds) { Stop-Process -Id $r.P.Id -Force; $r.Corte = $true } }
    while ($next -lt $Roles.Count -and @($run | Where-Object { -not $_.P.HasExited }).Count -lt $A) {
        $role = $Roles[$next]; $dir = Join-Path $base $role
        New-Item -ItemType Directory -Force $dir | Out-Null
        $ga = @("-ratmsAutoTest", "-autoTestOut", "`"$dir`"", "-autoTestPort", (7800 + $next), "-screen-fullscreen", "0", "-screen-width", $Width, "-screen-height", $Height, "-logFile", "`"$dir\player.log`"")
        if ($role -ne "general") { $ga += @("-autoTestRole", $role) }
        $run += [pscustomobject]@{ Role = $role; Dir = $dir; T = Get-Date; Corte = $false; P = (Start-Process -FilePath $Exe -ArgumentList $ga -PassThru) }
        $next++
    }
    Start-Sleep -Milliseconds 500
}
Write-Host "En: $base"
foreach ($r in $run) {
    $f = Join-Path $r.Dir "informe.txt"
    if ($r.Corte -or -not (Test-Path $f)) { Write-Host "== $($r.Role): SIN INFORME (se cortó o se cerró)"; continue }
    $bad = @(Get-Content $f -Encoding UTF8 | Where-Object { $_.StartsWith([string][char]0x2022) })
    Write-Host "== $($r.Role): $(if ($bad.Count) { "$($bad.Count) FALLOS" } else { 'OK' })"
    $bad | ForEach-Object { Write-Host "   $($_.Substring(0, [Math]::Min(220, $_.Length)))" }
}
