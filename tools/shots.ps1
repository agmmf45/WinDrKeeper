# Pictures of the windows and the bars for the README, drawn by the program's own code. They go to tools\shots.
param([string]$Out = "$PSScriptRoot\shots")
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$csc = "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$exe = Join-Path ([IO.Path]::GetTempPath()) 'WinDrKeeper-shots.exe'
& $csc /nologo /target:exe /main:Shots "/out:$exe" "/win32icon:$root\WinDrKeeper.ico" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll "$root\WinDrKeeper.cs" "$root\Interface.cs" "$root\Update.cs" "$PSScriptRoot\Shots.cs"
if ($LASTEXITCODE) { throw "csc: $LASTEXITCODE" }
& $exe $Out
if ($LASTEXITCODE) { throw "shots: $LASTEXITCODE" }
Get-ChildItem $Out | Select-Object Name, Length
