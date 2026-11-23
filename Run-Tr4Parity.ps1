# Runs the TR4 byte-parity golden tests (TestCategory=Tr4Parity) on every target framework of the test project and reports the result.
# Usage: powershell -ExecutionPolicy Bypass -File .\Run-Tr4Parity.ps1
& (Join-Path $PSScriptRoot 'Run-Parity.ps1') -Category 'Tr4Parity' -Label 'TR4 PARITY'
exit $LASTEXITCODE
