# Makes WinDrKeeper-Setup.exe from WinDrKeeper.cs, Interface.cs and Update.cs with the C# compiler that Windows has. The version is at the top of WinDrKeeper.cs.
param([string]$Out = "$PSScriptRoot\WinDrKeeper-Setup.exe", [string]$Define = "RELEASE")  # TRIAL looks for updates on this computer
$ErrorActionPreference = 'Stop'
$csc = "$env:SystemRoot\Microsoft.NET\FrameworkArm64\v4.0.30319\csc.exe"
if (-not (Test-Path -LiteralPath $csc)) { $csc = "$env:SystemRoot\Microsoft.NET\Framework64\v4.0.30319\csc.exe" }
$icon = "$PSScriptRoot\WinDrKeeper.ico"

if (-not (Test-Path -LiteralPath $icon)) {  # a phone with a bar at its camera, and a plus
    Add-Type -AssemblyName System.Drawing
    $pictures = foreach ($n in 16, 20, 24, 32, 48, 64, 128, 256) {
        $b = New-Object Drawing.Bitmap $n, $n
        $g = [Drawing.Graphics]::FromImage($b); $g.SmoothingMode = 'AntiAlias'; $g.ScaleTransform($n / 64, $n / 64)
        $body = New-Object Drawing.Drawing2D.GraphicsPath
        foreach ($c in @(12, 2, 180), @(36, 2, 270), @(36, 46, 0), @(12, 46, 90)) { $body.AddArc($c[0], $c[1], 16, 16, $c[2], 90) }
        $body.CloseFigure()
        $g.FillPath((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(240, 240, 240))), $body)
        $head = New-Object Drawing.Drawing2D.GraphicsPath
        $head.AddArc(12, 2, 16, 16, 180, 90); $head.AddArc(36, 2, 16, 16, 270, 90); $head.AddLine(52, 19, 12, 19); $head.CloseFigure()
        $g.FillPath((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(18, 18, 18))), $head)
        $orange = New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(240, 138, 58))
        $g.FillEllipse($orange, 27, 6.5, 10, 10)
        $g.FillRectangle($orange, 28.5, 27, 7, 25)
        $g.FillRectangle($orange, 19.5, 36, 25, 7)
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

& $csc /nologo /target:winexe /optimize+ /warn:4 "/define:$Define" "/out:$Out" "/win32icon:$icon" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll "$PSScriptRoot\WinDrKeeper.cs" "$PSScriptRoot\Interface.cs" "$PSScriptRoot\Update.cs"
if ($LASTEXITCODE) { throw "csc: $LASTEXITCODE" }
'{0}, version {1}, {2} KB' -f $Out, (Get-Item -LiteralPath $Out).VersionInfo.FileVersion, [math]::Round((Get-Item -LiteralPath $Out).Length / 1KB)
