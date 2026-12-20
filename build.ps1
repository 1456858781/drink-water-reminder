# 构建脚本：生成图标并用系统自带的 .NET Framework 4 编译器编译为单文件 exe
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$src  = Join-Path $root 'src'
$csc  = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$ico  = Join-Path $src 'app.ico'
$exe  = Join-Path $root '喝水智能提醒.exe'

# 1) 生成水滴图标 app.ico
Add-Type -AssemblyName System.Drawing
$bmp = New-Object System.Drawing.Bitmap 64, 64
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([System.Drawing.Color]::Transparent)
$path = New-Object System.Drawing.Drawing2D.GraphicsPath
$cx = 32.0; $top = 2.0; $bottom = 62.0; $rad = 19.0; $cy = $bottom - $rad
$midY = $top + ($cy - $top) * 0.45
$path.AddBezier([float]$cx, [float]$top, [float]($cx - $rad * 0.5), [float]$midY, [float]($cx - $rad), [float]($cy - $rad * 0.75), [float]($cx - $rad), [float]$cy)
$path.AddArc([float]($cx - $rad), [float]($cy - $rad), [float]($rad * 2), [float]($rad * 2), 180, -180)
$path.AddBezier([float]($cx + $rad), [float]$cy, [float]($cx + $rad), [float]($cy - $rad * 0.75), [float]($cx + $rad * 0.5), [float]$midY, [float]$cx, [float]$top)
$path.CloseFigure()
$rect = New-Object System.Drawing.RectangleF 0, 0, 64, 64
$lb = New-Object System.Drawing.Drawing2D.LinearGradientBrush $rect, ([System.Drawing.Color]::FromArgb(110, 190, 255)), ([System.Drawing.Color]::FromArgb(37, 99, 235)), 90.0
$g.FillPath($lb, $path)
$hb = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(120, 255, 255, 255))
$g.FillEllipse($hb, [float](32 - $rad * 0.62), [float]($cy - $rad * 0.38), [float]($rad * 0.42), [float]($rad * 0.62))
$h = $bmp.GetHicon()
$icon = [System.Drawing.Icon]::FromHandle($h)
$fs = [System.IO.File]::Create($ico)
$icon.Save($fs)
$fs.Close()
$icon.Dispose(); $bmp.Dispose(); $g.Dispose(); $path.Dispose(); $lb.Dispose(); $hb.Dispose()

# 2) 编译
$files = Get-ChildItem -LiteralPath $src -Filter *.cs | ForEach-Object { $_.FullName }
& $csc /nologo /codepage:65001 /target:winexe /platform:anycpu /optimize+ "/win32icon:$ico" "/out:$exe" `
    /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll @files
if ($LASTEXITCODE -ne 0) { throw "编译失败，退出码 $LASTEXITCODE" }
Get-Item -LiteralPath $exe | Select-Object FullName, Length, LastWriteTime
