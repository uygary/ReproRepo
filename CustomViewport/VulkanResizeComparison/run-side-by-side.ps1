param(
    [switch]$AutoTest
)

$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $false

Push-Location $PSScriptRoot
$procBefore = $null
$procAfter = $null

try {
    Write-Host "Building both apps with nuget.win.config..."
    dotnet restore --configfile nuget.win.config Before_3_8_6_1/Before_3_8_6_1.csproj
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to restore Before_3_8_6_1.csproj (exit code $LASTEXITCODE)."
    }

    dotnet restore --configfile nuget.win.config After_3_8_7_Local20/After_3_8_7_Local20.csproj
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to restore After_3_8_7_Local20.csproj (exit code $LASTEXITCODE)."
    }

    dotnet build --no-restore -c Release Before_3_8_6_1/Before_3_8_6_1.csproj
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to build Before_3_8_6_1.csproj (exit code $LASTEXITCODE)."
    }

    dotnet build --no-restore -c Release After_3_8_7_Local20/After_3_8_7_Local20.csproj
    if ($LASTEXITCODE -ne 0) {
        throw "Failed to build After_3_8_7_Local20.csproj (exit code $LASTEXITCODE)."
    }

    $beforeExe = Join-Path $PSScriptRoot 'Before_3_8_6_1\bin\win\Release\net8.0\Before_3_8_6_1.exe'
    $afterExe  = Join-Path $PSScriptRoot 'After_3_8_7_Local20\bin\win\Release\net8.0\After_3_8_7_Local20.exe'

    if (-not (Test-Path $beforeExe)) {
        throw "Expected executable not found: $beforeExe"
    }
    if (-not (Test-Path $afterExe)) {
        throw "Expected executable not found: $afterExe"
    }

    if ($AutoTest) {
        Write-Host ""
        Write-Host "=== Running AutoTest: Before (3.8.6.1) ==="
        & $beforeExe --label "Before 3.8.6.1" --auto-test
        $beforeExitCode = $LASTEXITCODE
        Write-Host "[Before 3.8.6.1] AutoTest exited with code $beforeExitCode"

        Write-Host ""
        Write-Host "=== Running AutoTest: After (3.8.7-local.20) ==="
        & $afterExe --label "After 3.8.7-local.20" --auto-test
        $afterExitCode = $LASTEXITCODE
        Write-Host "[After 3.8.7-local.20] AutoTest exited with code $afterExitCode"

        exit $afterExitCode
    }

    Write-Host "Launching Before (3.8.6.1) and After (3.8.7-local.20) side by side..."
    Write-Host "Controls: Drag one window aside so both are visible, drag window borders to resize, press SPACE to toggle ApplyChanges (1000x700 <-> 1120x740), ESC to exit."

    $procBefore = Start-Process -FilePath $beforeExe -ArgumentList '--label "Before 3.8.6.1"' -NoNewWindow -PassThru
    $procAfter  = Start-Process -FilePath $afterExe -ArgumentList '--label "After 3.8.7-local.20"' -NoNewWindow -PassThru

    Wait-Process -Id $procBefore.Id, $procAfter.Id -ErrorAction SilentlyContinue
}
finally {
    if ($procBefore -and -not $procBefore.HasExited) {
        Stop-Process -Id $procBefore.Id -Force -ErrorAction SilentlyContinue
    }
    if ($procAfter -and -not $procAfter.HasExited) {
        Stop-Process -Id $procAfter.Id -Force -ErrorAction SilentlyContinue
    }
    Pop-Location
}
