# Runs the byte-parity golden tests of a category on every target framework of the test project and reports the result.
# dotnet test runs the suite on every framework and fails when any of them fails, so PARITY PASSED means every framework passed.
# Usage: powershell -ExecutionPolicy Bypass -File .\Run-Parity.ps1 [-Category Tr4Parity] [-Label 'TR4 PARITY']
# The default runs the VB6 golden tests (TestCategory=Parity).
param(
    [string]$Category = 'Parity',
    [string]$Label = 'PARITY'
)

$ErrorActionPreference = 'Stop'

Push-Location $PSScriptRoot

try
{
    Write-Host "Running $Label suite (TestCategory=$Category)..." -ForegroundColor Cyan

    # --blame-hang-timeout ends a hung test host, so a stuck test fails the run instead of waiting forever.
    dotnet test IrisScript.slnx --filter "TestCategory=$Category" --blame-hang-timeout 5m -v:q

    if ($LASTEXITCODE -ne 0)
    {
        Write-Host "$Label FAILED" -ForegroundColor Red
        exit $LASTEXITCODE
    }

    Write-Host "$Label PASSED" -ForegroundColor Green
}
finally
{
    Pop-Location
}
