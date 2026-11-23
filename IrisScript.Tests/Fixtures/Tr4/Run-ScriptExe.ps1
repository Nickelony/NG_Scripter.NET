# Compiles each workspace of this folder with the DOS script.exe under DOSBox and stores the files it writes in the
# "script.exe Outputs" folder of the workspace, which the Tr4Parity tests compare the TR4 dialect with.
# Usage: powershell -ExecutionPolicy Bypass -File .\Run-ScriptExe.ps1 -TideDos 'C:\TombIDE\TIDE\DOS' [-Workspace <name>]
# -TideDos is the DOS folder of a TombIDE installation: it holds DOSBox.exe, SDL.dll and SDL_net.dll, and its TR4 folder holds
# SCRIPT.EXE and DOS4GW.EXE.
param(
    [Parameter(Mandatory = $true)][string]$TideDos,
    [string]$Workspace
)

$ErrorActionPreference = 'Stop'

$dosBox = Join-Path $TideDos 'DOSBox.exe'
$scriptExeFolder = Join-Path $TideDos 'TR4'

foreach ($required in @($dosBox, (Join-Path $scriptExeFolder 'SCRIPT.EXE'), (Join-Path $scriptExeFolder 'DOS4GW.EXE')))
{
    if (-not (Test-Path -LiteralPath $required))
    {
        throw "Missing $required"
    }
}

# DOSBox mounts a plain folder as drive C, so each run gets a scratch folder of its own, as TombIDE copies the script into
# the compiler folder.
$scratchRoot = Join-Path ([System.IO.Path]::GetTempPath()) ('script-exe-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $scratchRoot | Out-Null

try
{
    $workspaces = Get-ChildItem -LiteralPath $PSScriptRoot -Directory | Where-Object { -not $Workspace -or $_.Name -eq $Workspace }

    foreach ($folder in $workspaces)
    {
        $source = Join-Path $folder.FullName 'Workspace'
        $output = Join-Path $folder.FullName 'script.exe Outputs'
        $scratch = Join-Path $scratchRoot $folder.Name

        New-Item -ItemType Directory -Path $scratch | Out-Null
        Copy-Item -Path (Join-Path $scriptExeFolder '*') -Destination $scratch
        Copy-Item -Path (Join-Path $source '*') -Destination $scratch

        # The command line of TombIDE's Tr4ScriptBuilder, with the log written to the compiler folder.
        $arguments = "-c `"mount C '$scratch'`" -c `"C:`" -c `"script script.txt >> logs.txt`" -c `"exit`" -noconsole"
        $process = Start-Process -FilePath $dosBox -ArgumentList $arguments -WorkingDirectory $TideDos -PassThru -WindowStyle Hidden

        # A hung DOSBox ends the run, so a stuck compile cannot wait forever.
        if (-not $process.WaitForExit(120000))
        {
            $process.Kill()
            throw "$($folder.Name): DOSBox did not finish within 2 minutes."
        }

        if (-not (Test-Path -LiteralPath (Join-Path $scratch 'SCRIPT.DAT')))
        {
            Write-Host "$($folder.Name): script.exe wrote no SCRIPT.DAT" -ForegroundColor Red
            continue
        }

        New-Item -ItemType Directory -Force -Path $output | Out-Null
        Get-ChildItem -LiteralPath $output -Filter '*.dat' | Remove-Item
        Get-ChildItem -LiteralPath $scratch -Filter '*.DAT' | Copy-Item -Destination $output
        Copy-Item -LiteralPath (Join-Path $scratch 'LOGS.TXT') -Destination (Join-Path $output 'script.exe log.txt')

        Write-Host "$($folder.Name): $((Get-ChildItem -LiteralPath $output -Filter '*.dat').Count) .dat files" -ForegroundColor Green
    }
}
finally
{
    Remove-Item -LiteralPath $scratchRoot -Recurse -Force -ErrorAction SilentlyContinue
}
