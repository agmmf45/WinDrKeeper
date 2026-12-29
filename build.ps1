# Makes WindowKeeper-Setup.exe from WindowKeeper.cs with the C# compiler that Windows has. The version is at the top of the source.
param([string]$Out = "$PSScriptRoot\WindowKeeper-Setup.exe")
$ErrorActionPreference = 'Stop'
$csc = "$env:SystemRoot\Microsoft.NET\FrameworkArm64\v4.0.30319\csc.exe"
if (-not (Test-Path -LiteralPath $csc)) { $csc = "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe" }
$icon = "$PSScriptRoot\WindowKeeper.ico"

if (-not (Test-Path -LiteralPath $icon)) {  # a phone with a bar at its camera
    Add-Type -AssemblyName System.Drawing
    $pictures = foreach ($n in 16, 20, 24, 32, 48, 64, 128, 256) {
        $b = New-Object Drawing.Bitmap $n, $n
        $g = [Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'; $g.ScaleTransform($n / 64, $n / 64)
        $body = New-Object Drawing.Drawing2D.GraphicsPath
        foreach ($c in @(14, 2, 180), @(38, 2, 270), @(38, 50, 0), @(14, 50, 90)) { $body.AddArc($c[0], $c[1], 12, 12, $c[2], 90) }
        $body.CloseFigure()
        $g.FillPath((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(0, 120, 212))), $body)
        $g.SetClip($body); $g.FillRectangle([Drawing.Brushes]::Black, 0, 0, 64, 16); $g.ResetClip()
        $g.FillEllipse([Drawing.Brushes]::White, 29, 6, 6, 6)
        $g.FillRectangle([Drawing.Brushes]::White, 19, 22, 26, 30)
        $g.FillRectangle((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(150, 200, 240))), 19, 22, 26, 7)
        $g.Dispose()
        $m = New-Object IO.MemoryStream; $b.Save($m, [Drawing.Imaging.ImageFormat]::Png); $b.Dispose()
        , @($n, $m.ToArray())
    }
    $f = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $f
    $w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]$pictures.Count)
    $at = 6 + 16 * $pictures.Count
    foreach ($p in $pictures) {
        $w.Write([byte]($p[0] % 256)); $w.Write([byte]($p[0] % 256)); $w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]32)
        $w.Write([int]$p[1].Length); $w.Write([int]$at); $at += $p[1].Length
    }
    foreach ($p in $pictures) { $w.Write([byte[]]$p[1]) }
    [IO.File]::WriteAllBytes($icon, $f.ToArray())
}

& $csc /nologo /target:winexe /optimize+ /warn:4 "/out:$Out" "/win32icon:$icon" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll "$PSScriptRoot\WindowKeeper.cs"
if ($LASTEXITCODE) { throw "csc: $LASTEXITCODE" }
'{0}, version {1}, {2} KB' -f $Out, (Get-Item -LiteralPath $Out).VersionInfo.FileVersion, [math]::Round((Get-Item -LiteralPath $Out).Length / 1KB)
